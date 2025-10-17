using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using XmlAnonymizer.Core.Anonymizers;
using XmlAnonymizer.Core.Selectors;

namespace XmlAnonymizer.Core.Processing;

/// <summary>
/// Streaming XML processor that anonymizes matching elements and attributes.
/// </summary>
public class XmlAnonymizerProcessor
{
    private readonly List<CompiledRule> _rules;
    private readonly AnonymizerFactory _factory;
    private readonly ProcessingStatistics _stats;

    public XmlAnonymizerProcessor(List<CompiledRule> rules, AnonymizerFactory factory)
    {
        _rules = rules;
        _factory = factory;
        _stats = new ProcessingStatistics();
    }

    public ProcessingStatistics Statistics => _stats;

    /// <summary>
    /// Processes an XML file and writes the anonymized output.
    /// </summary>
    public void ProcessFile(string inputPath, string outputPath, Encoding? encoding = null)
    {
        _stats.FilesProcessed++;

        try
        {
            // Detect encoding if not specified
            var detectedEncoding = encoding ?? DetectEncoding(inputPath);

            // Create secure XML reader settings
            var readerSettings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreWhitespace = false,
                IgnoreComments = false
            };

            // Ensure output directory exists
            var outputDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            // Check if we have cascade rules
            var cascadeRules = _rules.Where(r => r.Cascade).ToList();
            Dictionary<string, Dictionary<string, string>> replacementMappings;

            if (cascadeRules.Any())
            {
                // Two-pass processing for cascade rules
                // Pass A: Gather mappings
                replacementMappings = new Dictionary<string, Dictionary<string, string>>();
                foreach (var rule in cascadeRules)
                {
                    replacementMappings[rule.Id] = new Dictionary<string, string>();
                }

                using (var inputStream = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var reader = XmlReader.Create(inputStream, readerSettings))
                {
                    GatherReplacementMappings(reader, cascadeRules, replacementMappings);
                }

                // Store mappings in statistics
                foreach (var (ruleId, mappings) in replacementMappings)
                {
                    if (!_stats.ReplacementMappingsByRule.ContainsKey(ruleId))
                    {
                        _stats.ReplacementMappingsByRule[ruleId] = new Dictionary<string, string>();
                    }
                    foreach (var (original, replacement) in mappings)
                    {
                        if (!_stats.ReplacementMappingsByRule[ruleId].ContainsKey(original))
                        {
                            _stats.ReplacementMappingsByRule[ruleId][original] = replacement;
                        }
                    }
                }
            }
            else
            {
                replacementMappings = new Dictionary<string, Dictionary<string, string>>();
            }

            // Pass B (or single pass if no cascade): Process and write
            var writerSettings = new XmlWriterSettings
            {
                Encoding = detectedEncoding,
                Indent = false, // Preserve original formatting
                OmitXmlDeclaration = false,
                CloseOutput = true
            };

            using var processInputStream = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var processReader = XmlReader.Create(processInputStream, readerSettings);
            using var outputStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);
            using var writer = XmlWriter.Create(outputStream, writerSettings);

            ProcessXml(processReader, writer, replacementMappings);

            _stats.FilesSucceeded++;
        }
        catch (Exception ex)
        {
            _stats.FilesFailed++;
            _stats.Errors.Add($"Error processing {inputPath}: {ex.Message}");
            throw;
        }
    }

    private void GatherReplacementMappings(
        XmlReader reader,
        List<CompiledRule> cascadeRules,
        Dictionary<string, Dictionary<string, string>> replacementMappings)
    {
        var pathStack = new Stack<string>();
        var currentPath = "";

        while (reader.Read())
        {
            switch (reader.NodeType)
            {
                case XmlNodeType.Element:
                    {
                        var elementName = GetQualifiedName(reader);
                        pathStack.Push(elementName);
                        currentPath = "/" + string.Join("/", pathStack.Reverse());

                        // Process attributes for cascade rules
                        if (reader.HasAttributes)
                        {
                            for (int i = 0; i < reader.AttributeCount; i++)
                            {
                                reader.MoveToAttribute(i);
                                var attrName = reader.Name;
                                var attrValue = reader.Value;

                                // Find matching cascade rules for this attribute
                                var matchingRules = cascadeRules.Where(r =>
                                    r.Target == "attribute" &&
                                    r.Attribute == attrName &&
                                    r.Matches(currentPath)).ToList();

                                foreach (var rule in matchingRules)
                                {
                                    if (!string.IsNullOrEmpty(attrValue) && !replacementMappings[rule.Id].ContainsKey(attrValue))
                                    {
                                        var anonymizer = _factory.Create(rule.Method, rule.Params);
                                        var replacement = anonymizer.Anonymize(attrValue);
                                        replacementMappings[rule.Id][attrValue] = replacement;
                                    }
                                }
                            }
                            reader.MoveToElement();
                        }

                        if (reader.IsEmptyElement)
                        {
                            pathStack.Pop();
                            currentPath = pathStack.Count > 0 ? "/" + string.Join("/", pathStack.Reverse()) : "";
                        }
                        break;
                    }

                case XmlNodeType.Text:
                case XmlNodeType.CDATA:
                case XmlNodeType.SignificantWhitespace:
                    {
                        var textValue = reader.Value;

                        // Find matching cascade rules for text
                        var matchingRules = cascadeRules.Where(r =>
                            r.Target == "text" &&
                            r.Matches(currentPath)).ToList();

                        foreach (var rule in matchingRules)
                        {
                            if (!string.IsNullOrEmpty(textValue) && !replacementMappings[rule.Id].ContainsKey(textValue))
                            {
                                var anonymizer = _factory.Create(rule.Method, rule.Params);
                                var replacement = anonymizer.Anonymize(textValue);
                                replacementMappings[rule.Id][textValue] = replacement;
                            }
                        }
                        break;
                    }

                case XmlNodeType.EndElement:
                    {
                        if (pathStack.Count > 0)
                        {
                            pathStack.Pop();
                            currentPath = pathStack.Count > 0 ? "/" + string.Join("/", pathStack.Reverse()) : "";
                        }
                        break;
                    }
            }
        }
    }

    private void ProcessXml(XmlReader reader, XmlWriter writer, Dictionary<string, Dictionary<string, string>> replacementMappings)
    {
        var pathStack = new Stack<string>();
        var currentPath = "";

        // Build cascade replacement patterns
        var cascadeReplacements = BuildCascadeReplacements(replacementMappings);

        while (reader.Read())
        {
            switch (reader.NodeType)
            {
                case XmlNodeType.Element:
                    {
                        var elementName = GetQualifiedName(reader);
                        pathStack.Push(elementName);
                        currentPath = "/" + string.Join("/", pathStack.Reverse());

                        writer.WriteStartElement(reader.Prefix, reader.LocalName, reader.NamespaceURI);

                        // Process attributes
                        if (reader.HasAttributes)
                        {
                            for (int i = 0; i < reader.AttributeCount; i++)
                            {
                                reader.MoveToAttribute(i);
                                var attrName = reader.Name;
                                var attrValue = reader.Value;

                                // Find matching rules for this attribute
                                var matchingRules = _rules.Where(r =>
                                    r.Target == "attribute" &&
                                    r.Attribute == attrName &&
                                    r.Matches(currentPath)).ToList();

                                if (matchingRules.Any())
                                {
                                    // Apply first matching rule
                                    var rule = matchingRules.First();
                                    
                                    // Use precomputed mapping if available, otherwise compute
                                    if (rule.Cascade && replacementMappings.ContainsKey(rule.Id) && 
                                        replacementMappings[rule.Id].ContainsKey(attrValue))
                                    {
                                        attrValue = replacementMappings[rule.Id][attrValue];
                                    }
                                    else
                                    {
                                        var anonymizer = _factory.Create(rule.Method, rule.Params);
                                        attrValue = anonymizer.Anonymize(attrValue);
                                    }
                                    _stats.RuleApplications[rule.Id] = _stats.RuleApplications.GetValueOrDefault(rule.Id) + 1;
                                }

                                writer.WriteAttributeString(reader.Prefix, reader.LocalName, reader.NamespaceURI, attrValue);
                            }
                            reader.MoveToElement();
                        }

                        if (reader.IsEmptyElement)
                        {
                            pathStack.Pop();
                            currentPath = pathStack.Count > 0 ? "/" + string.Join("/", pathStack.Reverse()) : "";
                            writer.WriteEndElement();
                        }
                        break;
                    }

                case XmlNodeType.Text:
                case XmlNodeType.CDATA:
                case XmlNodeType.SignificantWhitespace:
                    {
                        var textValue = reader.Value;

                        // Find matching rules for text
                        var matchingRules = _rules.Where(r =>
                            r.Target == "text" &&
                            r.Matches(currentPath)).ToList();

                        if (matchingRules.Any())
                        {
                            // Apply first matching rule
                            var rule = matchingRules.First();
                            
                            // Use precomputed mapping if available, otherwise compute
                            if (rule.Cascade && replacementMappings.ContainsKey(rule.Id) && 
                                replacementMappings[rule.Id].ContainsKey(textValue))
                            {
                                textValue = replacementMappings[rule.Id][textValue];
                            }
                            else
                            {
                                var anonymizer = _factory.Create(rule.Method, rule.Params);
                                textValue = anonymizer.Anonymize(textValue);
                            }
                            _stats.RuleApplications[rule.Id] = _stats.RuleApplications.GetValueOrDefault(rule.Id) + 1;
                        }

                        // Apply cascade replacements to all text nodes
                        textValue = ApplyCascadeReplacements(textValue, cascadeReplacements);

                        if (reader.NodeType == XmlNodeType.CDATA)
                        {
                            writer.WriteCData(textValue);
                        }
                        else
                        {
                            writer.WriteString(textValue);
                        }
                        break;
                    }

                case XmlNodeType.EndElement:
                    {
                        if (pathStack.Count > 0)
                        {
                            pathStack.Pop();
                            currentPath = pathStack.Count > 0 ? "/" + string.Join("/", pathStack.Reverse()) : "";
                        }
                        writer.WriteEndElement();
                        break;
                    }

                case XmlNodeType.Comment:
                    writer.WriteComment(reader.Value);
                    break;

                case XmlNodeType.ProcessingInstruction:
                    writer.WriteProcessingInstruction(reader.Name, reader.Value);
                    break;

                case XmlNodeType.XmlDeclaration:
                    // Handled automatically by XmlWriter
                    break;

                case XmlNodeType.Whitespace:
                    writer.WriteWhitespace(reader.Value);
                    break;

                case XmlNodeType.DocumentType:
                    // Skip DTD for security
                    break;

                default:
                    // Copy other node types as-is
                    break;
            }
        }
    }

    private List<(CompiledRule rule, Regex regex, Dictionary<string, string> mappings)> BuildCascadeReplacements(
        Dictionary<string, Dictionary<string, string>> replacementMappings)
    {
        var cascadeReplacements = new List<(CompiledRule rule, Regex regex, Dictionary<string, string> mappings)>();

        foreach (var rule in _rules.Where(r => r.Cascade))
        {
            if (replacementMappings.ContainsKey(rule.Id) && replacementMappings[rule.Id].Any())
            {
                var mappings = replacementMappings[rule.Id];
                
                // Sort by length descending to match longer strings first
                var sortedKeys = mappings.Keys.OrderByDescending(k => k.Length).ToList();
                
                // Build regex pattern from all original values
                var escapedPatterns = sortedKeys.Select(Regex.Escape);
                var pattern = string.Join("|", escapedPatterns);
                
                var regexOptions = RegexOptions.Compiled;
                if (!rule.CaseSensitive)
                {
                    regexOptions |= RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
                }
                
                var regex = new Regex(pattern, regexOptions);
                cascadeReplacements.Add((rule, regex, mappings));
            }
        }

        return cascadeReplacements;
    }

    private string ApplyCascadeReplacements(
        string text,
        List<(CompiledRule rule, Regex regex, Dictionary<string, string> mappings)> cascadeReplacements)
    {
        if (string.IsNullOrEmpty(text) || !cascadeReplacements.Any())
        {
            return text;
        }

        // Apply cascade replacements in rule order
        foreach (var (rule, regex, mappings) in cascadeReplacements)
        {
            text = regex.Replace(text, match =>
            {
                // Find the matching key in the mappings (case-insensitive if needed)
                if (rule.CaseSensitive)
                {
                    return mappings.ContainsKey(match.Value) ? mappings[match.Value] : match.Value;
                }
                else
                {
                    // Case-insensitive lookup
                    var key = mappings.Keys.FirstOrDefault(k => 
                        string.Equals(k, match.Value, StringComparison.OrdinalIgnoreCase));
                    return key != null ? mappings[key] : match.Value;
                }
            });
        }

        return text;
    }

    private string GetQualifiedName(XmlReader reader)
    {
        // Use prefix:localName for namespaced elements
        if (!string.IsNullOrEmpty(reader.Prefix))
        {
            return $"{reader.Prefix}:{reader.LocalName}";
        }
        return reader.LocalName;
    }

    private Encoding DetectEncoding(string filePath)
    {
        try
        {
            // Read the XML declaration to detect encoding
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var reader = new StreamReader(stream, true);
            reader.Peek(); // Trigger encoding detection
            return reader.CurrentEncoding;
        }
        catch
        {
            return Encoding.UTF8;
        }
    }
}



