// Copyright (c) 2025 DEMA Consulting
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using SharpYaml;
using SharpYaml.Events;
using SharpYaml.Model;

namespace DemaConsulting.VersionMark.Configuration;

/// <summary>
///     The part of <see cref="VersionMarkConfig"/> that loads the YAML text into SharpYaml's node tree.
/// </summary>
/// <remarks>
///     <para>
///         Kept in its own file so that everything that depends on how SharpYaml loads text is in one place: the
///         fixed limits, the checks that the node tree does not make for itself, and the conversion of a failure
///         into the reason and position that a diagnostic reports. The rest of the loader only reads the tree.
///     </para>
///     <para>
///         The tree is built only with <c>YamlSerializer.Deserialize&lt;YamlElement&gt;</c> and explicit options: a
///         nesting limit of <see cref="MaxNestingDepth"/> levels (a deeper document would overflow the stack, which
///         ends the process and cannot be caught) and an alias expansion limit of <see cref="MaxAliasExpansion"/>
///         nodes (an alias bomb). The unbounded model loader of SharpYaml (<c>YamlStream.Load</c>) has no alias
///         expansion limit and is never used. The text is always parsed as a string, never as a stream, because the
///         stream overloads decode strictly and throw for an undecodable byte, whereas the file is decoded
///         before it gets here.
///     </para>
///     <para>
///         The deserializer reads only the first document and accepts a repeated key, so the whole text is first
///         read as parsing events (no tree is built): that finds a syntax error anywhere, an alias of an anchor that
///         its document did not define earlier, and a repeated key in any mapping, which are reported as
///         <see cref="YamlException"/> with the position of the problem, as the loader has always reported them.
///         Only the first document is used; later documents are checked but otherwise ignored. The class holds no
///         state and is thread-safe.
///     </para>
/// </remarks>
public sealed partial record VersionMarkConfig
{
    /// <summary>
    ///     The fixed nesting limit, in levels of mappings and sequences.
    /// </summary>
    private const int MaxNestingDepth = 64;

    /// <summary>
    ///     The fixed limit on the number of nodes that the aliases of a document may expand to.
    /// </summary>
    private const int MaxAliasExpansion = 100_000;

    /// <summary>
    ///     The reason given for a key that a mapping holds twice.
    /// </summary>
    private const string DuplicateKeyReason = "Duplicate key";

    /// <summary>
    ///     Loads the first document of the text.
    /// </summary>
    /// <remarks>
    ///     A syntax error anywhere in the text takes precedence over the other failures, because the whole text is
    ///     read before the first document is used. Stateless and thread-safe.
    /// </remarks>
    /// <param name="yaml">The YAML text. Must not be null.</param>
    /// <returns>
    ///     The root node of the first document, or null for an empty or comment-only text. A document that holds
    ///     only a marker (<c>---</c>) is an empty scalar.
    /// </returns>
    /// <exception cref="YamlException">
    ///     Thrown when the text is not valid YAML, is nested beyond <see cref="MaxNestingDepth"/> levels, expands
    ///     aliases beyond <see cref="MaxAliasExpansion"/> nodes, or repeats a key within one mapping; the exception
    ///     carries the position of the problem.
    /// </exception>
    private static YamlElement? LoadDocument(string yaml)
    {
        // Read the whole text as events first: this finds what the tree does not check
        CheckEvents(yaml);

        // Build the tree of the first document with the bounded deserializer
        var options = new YamlSerializerOptions
        {
            MaxDepth = MaxNestingDepth,
            MaxAliasExpansion = MaxAliasExpansion,
            Schema = YamlSchemaKind.Core,
        };

        return YamlSerializer.Deserialize<YamlElement>(yaml, options);
    }

    /// <summary>
    ///     Reads the whole text as parsing events and checks everything that the tree would not.
    /// </summary>
    /// <remarks>
    ///     The checks are made document by document in the order of the text, so the first problem found is the one
    ///     reported. Anchors belong to one document, so an alias is checked against the anchors of its own document
    ///     only. An alias is not a <see cref="NodeEvent"/> in SharpYaml, so it is checked explicitly, and an alias
    ///     used as a mapping key takes part in the repeated-key check as the scalar it stands for. Stateless and
    ///     thread-safe.
    /// </remarks>
    /// <param name="yaml">The YAML text. Must not be null.</param>
    /// <exception cref="YamlException">Thrown for the first problem found.</exception>
    private static void CheckEvents(string yaml)
    {
        using var reader = new StringReader(yaml);
        var parser = Parser.CreateParser(reader, MaxNestingDepth);
        var anchors = new Dictionary<string, string?>(StringComparer.Ordinal);

        // One entry per open collection: the key set of a mapping, or null for a sequence
        var open = new Stack<MappingKeys?>();

        while (parser.MoveNext())
        {
            var current = parser.Current;

            // A document starts afresh: anchors do not carry from one document to the next
            if (current is DocumentStart)
            {
                anchors.Clear();
                continue;
            }

            // The end of a collection closes its key set
            if (current is MappingEnd or SequenceEnd)
            {
                open.Pop();
                continue;
            }

            // Every other event of interest is a node: an alias, a scalar, or the start of a collection
            if (current is not (NodeEvent or AnchorAlias))
            {
                continue;
            }

            // An alias must name an anchor that the document defined earlier
            string? aliasedText = null;
            if (current is AnchorAlias alias && !anchors.TryGetValue(alias.Value, out aliasedText))
            {
                throw new YamlException(alias.Start, alias.End, $"Found an alias '*{alias.Value}' referencing an unknown anchor.");
            }

            // A node inside a mapping is alternately a key and a value; a key is the text of a scalar, or of the
            // scalar that an alias stands for
            if (open.Count > 0 && open.Peek() is { } keys && keys.NextIsKey())
            {
                var keyText = current is Scalar scalarKey ? scalarKey.Value : aliasedText;
                if (keyText is not null && !keys.Add(keyText))
                {
                    throw new YamlException(current.Start, current.End, DuplicateKeyReason);
                }
            }

            // An anchor stands for the text of a scalar, and for no text when it is on a collection
            if (current is NodeEvent { Anchor: { Length: > 0 } anchor })
            {
                anchors[anchor] = (current as Scalar)?.Value;
            }

            // A collection holds the nodes that follow it until its end
            if (current is MappingStart)
            {
                open.Push(new MappingKeys());
            }
            else if (current is SequenceStart)
            {
                open.Push(null);
            }
        }
    }

    /// <summary>
    ///     Describes a YAML failure for a message shown to the user.
    /// </summary>
    /// <remarks>
    ///     The <see cref="Exception.Message"/> of a SharpYaml failure starts with its own zero-based position, which
    ///     the diagnostic reports as a one-based line and column of its own, so the message is the
    ///     <see cref="YamlException.Reason"/>. An exception that has no reason is described by its message alone.
    ///     Stateless and thread-safe.
    /// </remarks>
    /// <param name="exception">The failure. Must not be null.</param>
    /// <returns>The reason for the failure.</returns>
    private static string Describe(YamlException exception) =>
        string.IsNullOrEmpty(exception.Reason) ? exception.Message : exception.Reason;

    /// <summary>
    ///     Gets the keys and values of a mapping, in document order.
    /// </summary>
    /// <remarks>
    ///     SharpYaml's annotations allow a mapping to hold a null value, but loading the text never produces one: a
    ///     key with no value has an empty scalar as its value. The annotation is resolved here, once, so that the
    ///     readers can rely on every value being a node. Stateless and thread-safe.
    /// </remarks>
    /// <param name="mapping">The mapping. Must not be null.</param>
    /// <returns>The key and value of each entry, in document order.</returns>
    private static IEnumerable<(YamlElement Key, YamlElement Value)> EntriesOf(YamlMapping mapping) =>
        mapping.Select(entry => (entry.Key, entry.Value!));

    /// <summary>
    ///     Gets the text of a scalar exactly as it was written, whatever its style or type.
    /// </summary>
    /// <remarks>
    ///     <c>123</c>, <c>true</c>, <c>~</c>, and an empty value are all kept as their written text (an empty
    ///     value is the empty string), as they always have been. Stateless and thread-safe.
    /// </remarks>
    /// <param name="scalar">The scalar node. Must not be null.</param>
    /// <returns>The written text of the scalar.</returns>
    private static string TextOf(YamlValue scalar) => scalar.Scalar.Value ?? string.Empty;

    /// <summary>
    ///     Gets the line that a diagnostic reports for a position.
    /// </summary>
    /// <remarks>
    ///     SharpYaml counts from zero. The loader has always reported one more than the one-based line of the
    ///     problem (the library it used before counted from one, and the loader added one again), and the position
    ///     of a diagnostic is user-visible, so that offset is kept here, in one place, unchanged. Stateless and
    ///     thread-safe.
    /// </remarks>
    /// <param name="mark">The position as SharpYaml counts it.</param>
    /// <returns>The line that the diagnostic reports.</returns>
    private static long DisplayLine(Mark mark) => mark.Line + 2L;

    /// <summary>
    ///     Gets the column that a diagnostic reports for a position.
    /// </summary>
    /// <remarks>
    ///     The column carries the same offset as the line; see <see cref="DisplayLine"/>. Stateless and thread-safe.
    /// </remarks>
    /// <param name="mark">The position as SharpYaml counts it.</param>
    /// <returns>The column that the diagnostic reports.</returns>
    private static long DisplayColumn(Mark mark) => mark.Column + 2L;

    /// <summary>
    ///     Gets the position where a node starts, as SharpYaml counts it (from zero).
    /// </summary>
    /// <remarks>
    ///     A node that an alias produced keeps the position of the anchor it copies. Stateless and thread-safe.
    /// </remarks>
    /// <param name="node">The node. Must not be null.</param>
    /// <returns>The start mark; the default mark for a node of an unknown kind.</returns>
    private static Mark StartOf(YamlElement node) =>
        node switch
        {
            YamlValue value => value.Scalar.Start,
            YamlMapping mapping => mapping.MappingStart.Start,
            YamlSequence sequence => sequence.SequenceStart.Start,
            _ => default,
        };

    /// <summary>
    ///     The keys seen so far in one mapping, and whether the next node of the mapping is a key.
    /// </summary>
    /// <remarks>
    ///     Keys are compared by their text with an ordinal comparison, whether they are plain or quoted, so
    ///     <c>a</c> and <c>'a'</c> repeat each other, and an alias of a scalar key repeats that scalar. A key that is
    ///     not a scalar is never compared. Not thread-safe; one instance serves one mapping of one read.
    /// </remarks>
    private sealed class MappingKeys
    {
        /// <summary>
        ///     The keys seen so far.
        /// </summary>
        private readonly HashSet<string> _keys = new(StringComparer.Ordinal);

        /// <summary>
        ///     Whether the next node of the mapping is a key.
        /// </summary>
        private bool _nextIsKey = true;

        /// <summary>
        ///     Takes the next node of the mapping and tells whether it is a key.
        /// </summary>
        /// <returns><see langword="true"/> when the node is a key; <see langword="false"/> when it is a value.</returns>
        public bool NextIsKey()
        {
            var isKey = _nextIsKey;
            _nextIsKey = !_nextIsKey;
            return isKey;
        }

        /// <summary>
        ///     Records a key.
        /// </summary>
        /// <param name="key">The text of the key.</param>
        /// <returns><see langword="true"/> when the key is new; <see langword="false"/> when the mapping has it already.</returns>
        public bool Add(string key) => _keys.Add(key);
    }
}
