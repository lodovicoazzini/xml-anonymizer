using System.Text;
using Xunit;
using XmlAnonymizer.Core.Anonymizers;
using XmlAnonymizer.Core.Configuration;
using XmlAnonymizer.Core.Processing;
using XmlAnonymizer.Core.Selectors;

namespace XmlAnonymizer.Tests;

public class IntegrationTests
{
    [Fact]
    public void ProcessFile_AnonymizesTextNodes()
    {
        // Arrange
        var inputXml = @"<?xml version=""1.0""?>
<root>
    <user>
        <name>John Doe</name>
        <email>john@example.com</email>
    </user>
</root>";

        var config = new AnonymizationConfig
        {
            Rules = new List<AnonymizationRule>
            {
                new() { Selector = "/root/user/email", Target = "text", Method = "replace_constant", 
                    Params = new Dictionary<string, object> { ["value"] = "[REDACTED]" } }
            }
        };

        var inputPath = Path.GetTempFileName();
        var outputPath = Path.GetTempFileName();

        try
        {
            File.WriteAllText(inputPath, inputXml);

            var compiledRules = config.Rules.Select(r => new CompiledRule(r)).ToList();
            var factory = new AnonymizerFactory(new byte[16]);
            var processor = new XmlAnonymizerProcessor(compiledRules, factory);

            // Act
            processor.ProcessFile(inputPath, outputPath);

            // Assert
            var outputXml = File.ReadAllText(outputPath);
            Assert.Contains("[REDACTED]", outputXml);
            Assert.DoesNotContain("john@example.com", outputXml);
            Assert.Contains("John Doe", outputXml); // Should not be anonymized
        }
        finally
        {
            File.Delete(inputPath);
            File.Delete(outputPath);
        }
    }

    [Fact]
    public void ProcessFile_AnonymizesAttributes()
    {
        // Arrange
        var inputXml = @"<?xml version=""1.0""?>
<root>
    <user id=""12345"" email=""john@example.com"">
        <name>John Doe</name>
    </user>
</root>";

        var config = new AnonymizationConfig
        {
            Rules = new List<AnonymizationRule>
            {
                new() { Selector = "/root/user", Target = "attribute", Attribute = "email", 
                    Method = "replace_constant", Params = new Dictionary<string, object> { ["value"] = "[REDACTED]" } }
            }
        };

        var inputPath = Path.GetTempFileName();
        var outputPath = Path.GetTempFileName();

        try
        {
            File.WriteAllText(inputPath, inputXml);

            var compiledRules = config.Rules.Select(r => new CompiledRule(r)).ToList();
            var factory = new AnonymizerFactory(new byte[16]);
            var processor = new XmlAnonymizerProcessor(compiledRules, factory);

            // Act
            processor.ProcessFile(inputPath, outputPath);

            // Assert
            var outputXml = File.ReadAllText(outputPath);
            Assert.Contains("email=\"[REDACTED]\"", outputXml);
            Assert.DoesNotContain("john@example.com", outputXml);
            Assert.Contains("id=\"12345\"", outputXml); // Should not be anonymized
        }
        finally
        {
            File.Delete(inputPath);
            File.Delete(outputPath);
        }
    }

    [Fact]
    public void ProcessFile_HandlesWildcards()
    {
        // Arrange
        var inputXml = @"<?xml version=""1.0""?>
<root>
    <user>
        <contact>
            <email>user1@example.com</email>
        </contact>
    </user>
    <admin>
        <contact>
            <email>admin@example.com</email>
        </contact>
    </admin>
</root>";

        var config = new AnonymizationConfig
        {
            Rules = new List<AnonymizationRule>
            {
                new() { Selector = "/root/**/email", Target = "text", Method = "hash" }
            }
        };

        var inputPath = Path.GetTempFileName();
        var outputPath = Path.GetTempFileName();

        try
        {
            File.WriteAllText(inputPath, inputXml);

            var compiledRules = config.Rules.Select(r => new CompiledRule(r)).ToList();
            var factory = new AnonymizerFactory(new byte[16]);
            var processor = new XmlAnonymizerProcessor(compiledRules, factory);

            // Act
            processor.ProcessFile(inputPath, outputPath);

            // Assert
            var outputXml = File.ReadAllText(outputPath);
            Assert.DoesNotContain("user1@example.com", outputXml);
            Assert.DoesNotContain("admin@example.com", outputXml);
        }
        finally
        {
            File.Delete(inputPath);
            File.Delete(outputPath);
        }
    }

    [Fact]
    public void ProcessFile_GlobalTagAnywhere_AppliesEverywhere()
    {
        // Arrange: IBAN appears in multiple branches
        var inputXml = @"<?xml version=""1.0""?>
<root>
    <customer>
        <iban>DE89370400440532013000</iban>
        <accounts>
            <account>
                <iban>FR7630006000011234567890189</iban>
            </account>
        </accounts>
    </customer>
    <vendors>
        <vendor>
            <payments>
                <iban>IT60X0542811101000000123456</iban>
            </payments>
        </vendor>
    </vendors>
</root>";

        var config = new AnonymizationConfig
        {
            Rules = new List<AnonymizationRule>
            {
                new() { Selector = "/root/**/iban", Target = "text", Method = "hash" }
            }
        };

        var inputPath = Path.GetTempFileName();
        var outputPath = Path.GetTempFileName();

        try
        {
            File.WriteAllText(inputPath, inputXml, Encoding.UTF8);

            var compiledRules = config.Rules.Select(r => new CompiledRule(r)).ToList();
            var factory = new AnonymizerFactory(new byte[16]);
            var processor = new XmlAnonymizerProcessor(compiledRules, factory);

            // Act
            processor.ProcessFile(inputPath, outputPath);

            // Assert
            var outputXml = File.ReadAllText(outputPath, Encoding.UTF8);
            Assert.DoesNotContain("DE89370400440532013000", outputXml);
            Assert.DoesNotContain("FR7630006000011234567890189", outputXml);
            Assert.DoesNotContain("IT60X0542811101000000123456", outputXml);
        }
        finally
        {
            File.Delete(inputPath);
            File.Delete(outputPath);
        }
    }

    [Fact]
    public void ProcessFile_PreservesXmlStructure()
    {
        // Arrange
        var inputXml = @"<?xml version=""1.0"" encoding=""utf-8""?>
<root>
    <!-- This is a comment -->
    <user>
        <name>John</name>
        <data><![CDATA[Some CDATA content]]></data>
    </user>
</root>";

        var config = new AnonymizationConfig
        {
            Rules = new List<AnonymizationRule>
            {
                new() { Selector = "/root/user/name", Target = "text", Method = "remove" }
            }
        };

        var inputPath = Path.GetTempFileName();
        var outputPath = Path.GetTempFileName();

        try
        {
            File.WriteAllText(inputPath, inputXml);

            var compiledRules = config.Rules.Select(r => new CompiledRule(r)).ToList();
            var factory = new AnonymizerFactory(new byte[16]);
            var processor = new XmlAnonymizerProcessor(compiledRules, factory);

            // Act
            processor.ProcessFile(inputPath, outputPath);

            // Assert
            var outputXml = File.ReadAllText(outputPath);
            Assert.Contains("<!-- This is a comment -->", outputXml);
            Assert.Contains("<![CDATA[Some CDATA content]]>", outputXml);
            Assert.Contains("<name></name>", outputXml);
        }
        finally
        {
            File.Delete(inputPath);
            File.Delete(outputPath);
        }
    }
}

