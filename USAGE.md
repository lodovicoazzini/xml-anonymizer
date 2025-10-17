# XML Anonymizer - Usage Guide

## Quick Start

### 1. Build the Application

```powershell
.\build.ps1
```

The executable will be created in `XmlAnonymizer.CLI\bin\Release\net8.0\win-x64\publish\XmlAnonymizer.exe`

### 2. Prepare Your Configuration

Create a JSON configuration file with anonymization rules. See `samples/sample-config-basic.json` for a simple example.

### 3. Run the Anonymizer

```powershell
XmlAnonymizer.exe --root C:\data --config config.json --dry-run
```

Remove `--dry-run` to actually process files.

## Common Use Cases

### In-Place Anonymization with Backup

```powershell
XmlAnonymizer.exe --root C:\data --config config.json --backup
```

This will:
- Process all `*.xml` files in `C:\data` recursively
- Create `.bak` backup files
- Overwrite original files with anonymized versions

### Output to Different Directory

```powershell
XmlAnonymizer.exe --root C:\data --config config.json --out C:\anonymized
```

This will:
- Read from `C:\data`
- Write anonymized files to `C:\anonymized`
- Preserve directory structure
- Leave original files untouched

### Custom File Patterns

```powershell
XmlAnonymizer.exe --root C:\data --config config.json --include "**/*.xml;**/*.config" --exclude "**/test/**;**/backup/**"
```

### Performance Tuning

```powershell
XmlAnonymizer.exe --root C:\data --config config.json --parallel 16
```

Increase `--parallel` for faster processing on systems with many CPU cores.

### Deterministic Anonymization

```powershell
XmlAnonymizer.exe --root C:\data --config config.json --seed A1B2C3D4E5F6708192A3B4C5D6E7F801
```

Use a specific seed to ensure the same anonymization across multiple runs or systems.

## Configuration Examples

### Example 1: Hash Email Addresses

**config.json:**
```json
{
  "rules": [
    {
      "id": "hash_emails",
      "selector": "/root/**/email",
      "target": "text",
      "method": "hash"
    }
  ]
}
```

### Example 2: Mask Credit Card Numbers

**config.json:**
```json
{
  "rules": [
    {
      "id": "mask_cards",
      "selector": "/payment/creditCard",
      "target": "text",
      "method": "regex_substitute",
      "params": {
        "pattern": "\\d{4}-\\d{4}-\\d{4}-(\\d{4})",
        "replacement": "XXXX-XXXX-XXXX-$1"
      }
    }
  ]
}
```

### Example 3: Shift Dates by 90 Days

**config.json:**
```json
{
  "rules": [
    {
      "id": "shift_dates",
      "selector": "/patient/birthDate",
      "target": "text",
      "method": "date_shift",
      "params": {
        "days": 90
      }
    }
  ]
}
```

### Example 4: Cascade Replacements

**config.json:**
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

The `cascade` flag enables the anonymizer to replace the matched value everywhere it appears in text nodes throughout the XML file, not just at the selector location. This is useful when sensitive data appears in multiple places, such as IBANs that might be repeated in description fields.

- **cascade**: When `true`, after anonymizing the selector target, the tool searches all text nodes in the file and replaces any occurrences of the original value with the same replacement value. Default: `false`.
- **case_sensitive**: Controls whether cascade matching is case-sensitive. Default: `false` (case-insensitive).

**Important Notes:**
- Cascade only applies to text nodes, not attributes.
- Multiple identical originals will always map to the same replacement value.
- The final report will show all replacement mappings (original → replacement) per rule.

### Example 5: Multiple Rules

**config.json:**
```json
{
  "defaults": {
    "method": "hash"
  },
  "rules": [
    {
      "selector": "/users/user/email",
      "target": "text"
    },
    {
      "selector": "/users/user/phone",
      "target": "text",
      "method": "mask_number",
      "params": {
        "mask_char": "X"
      }
    },
    {
      "selector": "/users/user",
      "target": "attribute",
      "attribute": "ssn",
      "method": "replace_constant",
      "params": {
        "value": "XXX-XX-XXXX"
      }
    }
  ]
}
```

## Troubleshooting

### "Configuration file not found"

Ensure the path to your config file is correct. Use absolute paths or paths relative to the current directory.

### "No files to process"

Check your `--include` and `--exclude` patterns. By default, only `**/*.xml` files are processed.

### Out of Memory Errors

The tool uses streaming processing, so memory should not be an issue even for large files. If you encounter memory issues, try:
- Reducing `--parallel` value
- Processing files in smaller batches

### Slow Performance

- Increase `--parallel` to match your CPU cores
- Use SSD storage for better I/O performance
- Ensure antivirus software is not scanning each file as it's written

## Advanced Topics

### Namespaces

If your XML uses namespaces, define them in the configuration:

```json
{
  "namespaces": {
    "soap": "http://schemas.xmlsoap.org/soap/envelope/",
    "app": "http://myapp.com/schema"
  },
  "rules": [
    {
      "selector": "/soap:Envelope/soap:Body/app:User/app:Email",
      "target": "text",
      "method": "hash"
    }
  ]
}
```

### Wildcard Patterns

- `*` matches any single element: `/root/*/email`
- `**` matches any depth: `/root/**/email` (matches `/root/email`, `/root/user/email`, `/root/dept/user/email`, etc.)

### Global tag anonymization

To apply a rule to a tag regardless of its position, use the deep wildcard form before the tag name. Example: anonymize every `<iban>` element anywhere under `/root`:

```json
{
  "rules": [
    { "id": "all_ibans", "selector": "/root/**/iban", "target": "text", "method": "hash" }
  ]
}
```

For namespaced tags, include the prefix (define it in `namespaces` if needed):

```json
{
  "namespaces": { "fin": "http://example.com/finance" },
  "rules": [
    { "selector": "/root/**/fin:iban", "target": "text", "method": "hash" }
  ]
}
```

### Custom Encoding

Force specific output encoding:

```powershell
XmlAnonymizer.exe --root C:\data --config config.json --encoding UTF-16
```

## Support

For issues and questions, please refer to the README.md or create an issue in the repository.

