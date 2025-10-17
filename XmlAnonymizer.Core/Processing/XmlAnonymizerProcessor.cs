using System.Text;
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

            // Create XML writer settings
            var writerSettings = new XmlWriterSettings
            {
                Encoding = detectedEncoding,
                Indent = false, // Preserve original formatting
                OmitXmlDeclaration = false,
                CloseOutput = true
            };

            // Ensure output directory exists
            var outputDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            // Process with streaming
            using var inputStream = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var reader = XmlReader.Create(inputStream, readerSettings);
            using var outputStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);
            using var writer = XmlWriter.Create(outputStream, writerSettings);

            ProcessXml(reader, writer);

            _stats.FilesSucceeded++;
        }
        catch (Exception ex)
        {
            _stats.FilesFailed++;
            _stats.Errors.Add($"Error processing {inputPath}: {ex.Message}");
            throw;
        }
    }

    private void ProcessXml(XmlReader reader, XmlWriter writer)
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
                                    var anonymizer = _factory.Create(rule.Method, rule.Params);
                                    attrValue = anonymizer.Anonymize(attrValue);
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
                            var anonymizer = _factory.Create(rule.Method, rule.Params);
                            textValue = anonymizer.Anonymize(textValue);
                            _stats.RuleApplications[rule.Id] = _stats.RuleApplications.GetValueOrDefault(rule.Id) + 1;
                        }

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



