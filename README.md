# XML Anonymizer

A high-performance .NET 8 command-line tool for anonymizing XML files based on configurable rules. Designed for large-scale data anonymization with streaming processing and parallel execution.

## Features

- **Streaming Processing**: Handles large XML files efficiently without loading entire documents into memory
- **Parallel Execution**: Process multiple files simultaneously for maximum performance
- **Flexible Rules**: JSON-based configuration with XPath-like selectors supporting wildcards
- **Multiple Anonymization Methods**: Hash, regex substitution, masking, date shifting, and more
- **Deterministic**: Same inputs always produce the same outputs (with fixed seed)
- **Safe**: Disables external entities and dangerous XML features
- **Windows CLI**: Optimized for Windows environments

## Installation

### Build from Source

```bash
git clone <repository-url>
cd xml-anonymizer
dotnet build -c Release
dotnet publish XmlAnonymizer.CLI -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

The executable will be in `XmlAnonymizer.CLI/bin/Release/net8.0/win-x64/publish/XmlAnonymizer.exe`

## Usage

### Basic In-Place Anonymization

```bash
XmlAnonymizer --root C:\data --config rules.json
```

### Output to Different Directory

```bash
XmlAnonymizer --root C:\data --config rules.json --out C:\anonymized
```

### Dry Run (Preview Changes)

```bash
XmlAnonymizer --root C:\data --config rules.json --dry-run
```

### With Backup Files

```bash
XmlAnonymizer --root C:\data --config rules.json --backup
```

### Custom Include/Exclude Patterns

```bash
XmlAnonymizer --root C:\data --config rules.json --include "**/*.xml" --exclude "**/test/**"
```

### Export Replacement Mappings

Export the mapping of original values to anonymized values to a JSON file:

```bash
XmlAnonymizer --root C:\data --config rules.json --export-mappings mappings.json
```

The exported JSON file contains:
- Export timestamp
- Total number of rules and mappings
- All replacement mappings organized by rule ID

Example output:
```json
{
  "ExportTimestamp": "2025-10-17T16:30:59Z",
  "TotalRules": 2,
  "TotalMappings": 4,
  "Mappings": {
    "anonymize_emails": {
      "alice@example.com": "0a0df8824358827f5fe957e3d43475a5238a796f5f449c8907648bf87fa10f4b",
      "bob@example.com": "878020c91282ff40cac46714f3b3301d198236bb525e508b624d3a6ebd96081d"
    },
    "redact_ssn": {
      "123-45-6789": "XXX-XX-XXXX",
      "987-65-4321": "XXX-XX-XXXX"
    }
  }
}
```

### All Options

```
Options:
  --root <dir>           Root directory to scan (required)
  --config <file>        JSON configuration file (required)
  --out <dir>            Output directory (optional, default: in-place)
  --include "<globs>"    Include patterns (default: **/*.xml)
  --exclude "<globs>"    Exclude patterns (optional)
  --parallel <n>         Max parallel files (default: CPU cores)
  --dry-run              Preview without writing files
  --backup               Create .bak files for in-place operations
  --log <level>          Log level: trace|debug|info|warn|error (default: info)
  --seed <hex>           Hex string for deterministic hashing (default: zeros)
  --encoding <name>      Output encoding (default: source or UTF-8)
  --export-mappings <file> Export replacement mappings to JSON file
```

## Configuration

### JSON Rule Schema

Rules are defined in a JSON file with the following structure:

```json
{
  "namespaces": {
    "ns": "http://example.com/namespace"
  },
  "defaults": {
    "method": "hash"
  },
  "rules": [
    {
      "id": "anonymize_emails",
      "selector": "/root/user/email",
      "target": "text",
      "method": "hash"
    },
    {
      "id": "redact_ssn",
      "selector": "/root/**/ssn",
      "target": "text",
      "method": "replace_constant",
      "params": {
        "value": "XXX-XX-XXXX"
      }
    },
    {
      "id": "mask_phone",
      "selector": "/root/user",
      "target": "attribute",
      "attribute": "phone",
      "method": "mask_number",
      "params": {
        "mask_char": "X"
      }
    }
  ]
}
```

### Selectors

Selectors use an XPath-like syntax:

- **Absolute paths**: Must start with `/`
- **Exact match**: `/root/user/email`
- **Single wildcard**: `/root/*/email` (matches any single element)
- **Deep wildcard**: `/root/**/email` (matches at any depth)
- **Namespaces**: Use prefixes as they appear in the document: `/root/ns:user/email`

### Global tag anonymization (anywhere)

To anonymize a specific element everywhere it appears under a root, use the deep wildcard `**` before the element name. For example, to anonymize every `<iban>` element anywhere under `/root`:

```json
{
  "rules": [
    {
      "id": "hash_all_ibans",
      "selector": "/root/**/iban",
      "target": "text",
      "method": "hash"
    }
  ]
}
```

For namespaced elements, include the prefix as it appears in the XML:

```json
{
  "namespaces": { "fin": "http://example.com/finance" },
  "rules": [
    { "selector": "/root/**/fin:iban", "target": "text", "method": "hash" }
  ]
}
```

### Targets

- `"text"`: Element text content
- `"attribute"`: Element attribute (requires `attribute` field)

### Cascade Replacements

The `cascade` feature enables global replacement of anonymized values throughout the entire XML file. When enabled, after anonymizing values at the selector locations, the tool searches all text nodes in the file and replaces any other occurrences with the same replacement value.

**Use case example**: If you have an IBAN in `/root/account/iban` that also appears in `/root/account/description` or other text fields, enabling cascade ensures all occurrences are replaced consistently.

```json
{
  "rules": [
    {
      "id": "anonymize_iban",
      "selector": "/root/account/iban",
      "target": "text",
      "method": "hash",
      "cascade": true,
      "case_sensitive": false
    }
  ]
}
```

**Parameters**:
- **cascade** (boolean, default: `false`): When `true`, replaces all occurrences of the original value in text nodes throughout the file
- **case_sensitive** (boolean, default: `false`): Controls whether cascade matching is case-sensitive

**Important notes**:
- Cascade only applies to text nodes, not attributes
- Multiple identical values always map to the same replacement
- Case-insensitive matching (default) is culture-invariant
- The processing report shows all replacement mappings (original → replacement) per rule

### Anonymization Methods

#### `replace_constant`

Replace with a fixed value.

```json
{
  "method": "replace_constant",
  "params": {
    "value": "[REDACTED]"
  }
}
```

#### `remove`

Remove the value entirely (empty string).

```json
{
  "method": "remove"
}
```

#### `hash`

Deterministic cryptographic hash (SHA256).

```json
{
  "method": "hash",
  "params": {
    "format": "hex"  // or "base64"
  }
}
```

#### `regex_substitute`

Apply regex pattern substitution.

```json
{
  "method": "regex_substitute",
  "params": {
    "pattern": "\\d{3}-\\d{4}",
    "replacement": "XXX-XXXX"
  }
}
```

Supports capture groups:

```json
{
  "method": "regex_substitute",
  "params": {
    "pattern": "(\\w+)@(\\w+)\\.com",
    "replacement": "$1@[REDACTED].com"
  }
}
```

#### `mask_number`

Replace all digits with a mask character.

```json
{
  "method": "mask_number",
  "params": {
    "mask_char": "0"
  }
}
```

#### `shuffle_alpha`

Deterministically shuffle alphabetic characters while preserving case and non-alpha characters.

```json
{
  "method": "shuffle_alpha"
}
```

#### `date_shift`

Shift dates by a fixed number of days.

```json
{
  "method": "date_shift",
  "params": {
    "days": 30,
    "formats": ["yyyy-MM-dd", "MM/dd/yyyy"]
  }
}
```

## Examples

### Example 1: Anonymize Personal Data

**Input XML** (`data.xml`):

```xml
<?xml version="1.0"?>
<users>
  <user id="1">
    <name>John Doe</name>
    <email>john@example.com</email>
    <ssn>123-45-6789</ssn>
    <birthdate>1990-05-15</birthdate>
  </user>
</users>
```

**Configuration** (`config.json`):

```json
{
  "rules": [
    {
      "id": "hash_emails",
      "selector": "/users/user/email",
      "target": "text",
      "method": "hash"
    },
    {
      "id": "mask_ssn",
      "selector": "/users/user/ssn",
      "target": "text",
      "method": "replace_constant",
      "params": { "value": "XXX-XX-XXXX" }
    },
    {
      "id": "shift_dates",
      "selector": "/users/user/birthdate",
      "target": "text",
      "method": "date_shift",
      "params": { "days": 100 }
    }
  ]
}
```

**Command**:

```bash
XmlAnonymizer --root . --config config.json --include "data.xml"
```

### Example 2: Anonymize Nested Elements

**Input XML**:

```xml
<company>
  <department name="Sales">
    <employee email="alice@company.com">
      <contact>
        <email>alice.personal@email.com</email>
      </contact>
    </employee>
  </department>
  <department name="IT">
    <employee email="bob@company.com">
      <contact>
        <email>bob.personal@email.com</email>
      </contact>
    </employee>
  </department>
</company>
```

**Configuration**:

```json
{
  "rules": [
    {
      "selector": "/company/**/email",
      "target": "text",
      "method": "hash"
    },
    {
      "selector": "/company/department/employee",
      "target": "attribute",
      "attribute": "email",
      "method": "hash"
    }
  ]
}
```

This configuration anonymizes all email addresses (both text nodes and attributes) at any depth under `/company`.

## Performance

- **Streaming**: No memory limit based on file size
- **Parallel**: Processes multiple files simultaneously (configurable via `--parallel`)
- **Deterministic**: Results are reproducible with the same seed
- **Safe**: Atomic writes prevent data corruption

## Testing

Run tests:

```bash
dotnet test
```

Tests cover:
- Path matching with wildcards
- All anonymization methods
- Integration scenarios
- Namespace handling
- XML structure preservation

## Security Considerations

- **External Entities Disabled**: DTD processing is prohibited
- **Deterministic Hashing**: Use `--seed` with a strong random value for production
- **Backup Recommended**: Always test with `--dry-run` first
- **Sensitive Data**: The seed value should be kept secure if reversibility is a concern

## Troubleshooting

### Error: "Configuration file not found"

Ensure the path to `--config` is correct and the file exists.

### Error: "Selector must be an absolute path"

All selectors must start with `/`. Use `/root/element` instead of `root/element`.

### Malformed XML

The tool will skip malformed XML files and report them in the summary.

### Performance Issues

- Increase `--parallel` for more simultaneous file processing
- Use `--exclude` to skip unnecessary files
- Ensure adequate disk I/O performance

## License

MIT License (or your chosen license)

## Contributing

Contributions welcome! Please submit issues and pull requests.

## Roadmap

- [ ] Additional anonymization methods
- [ ] JSON and CSV support
- [ ] Custom anonymization plugins
- [ ] GUI frontend
- [ ] Cross-platform optimization

