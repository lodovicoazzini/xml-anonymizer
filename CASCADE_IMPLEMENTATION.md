# Cascade Anonymization Implementation

## Overview

The cascade feature has been successfully implemented to enable global replacement of anonymized values across XML files. When a rule has `cascade: true`, the anonymizer ensures that the same original value is always replaced with the same replacement value throughout the entire file.

## Implementation Summary

### 1. Configuration Changes

**Files Modified:**
- `XmlAnonymizer.Core/Configuration/AnonymizationConfig.cs`
- `config.schema.json`

**New Properties:**
- `cascade` (bool, default: false): Enables cascade replacement for the rule
- `case_sensitive` (bool, default: false): Controls case-sensitivity for cascade matching

### 2. Rule Compilation

**Files Modified:**
- `XmlAnonymizer.Core/Selectors/CompiledRule.cs`

**Changes:**
- Added `Cascade` and `CaseSensitive` properties to CompiledRule
- Constructor now extracts and stores these flags from AnonymizationRule

### 3. Statistics and Reporting

**Files Modified:**
- `XmlAnonymizer.Core/Processing/ProcessingStatistics.cs`

**Changes:**
- Added `ReplacementMappingsByRule` dictionary to track original→replacement mappings
- Updated `Merge()` to consolidate mappings across parallel processing
- Updated `PrintReport()` to display all replacement mappings grouped by rule

### 4. Two-Pass Processing

**Files Modified:**
- `XmlAnonymizer.Core/Processing/XmlAnonymizerProcessor.cs`

**Major Changes:**

#### Pass A: Gather Mappings
- New method: `GatherReplacementMappings()`
- Streams through XML file once
- For each cascade rule, collects original values at selector locations
- Computes replacement values using configured anonymizer
- Stores in dictionary: `original → replacement`

#### Pass B: Apply Replacements
- Updated `ProcessXml()` to accept replacement mappings
- New method: `BuildCascadeReplacements()` - builds regex patterns from mappings
- New method: `ApplyCascadeReplacements()` - applies regex replacements to text nodes
- For selector matches: uses precomputed mapping if available (ensures determinism)
- For all text nodes: applies cascade replacements using regex

#### Regex-Based Replacement
- Patterns built from escaped original values joined with `|`
- Longer strings matched first (sorted by length descending)
- Case-insensitive matching uses `RegexOptions.IgnoreCase | RegexOptions.CultureInvariant`
- Replacement lookup handles case-insensitive key matching

### 5. Documentation

**Files Modified:**
- `README.md`: Added "Cascade Replacements" section with examples
- `USAGE.md`: Added Example 4 demonstrating cascade with detailed notes
- `samples/sample-config-basic.json`: Updated to show cascade usage
- `samples/sample-cascade-data.xml`: New example file
- `samples/sample-cascade-config.json`: New example config

## Key Features

### Deterministic Mapping
- Same original value always maps to same replacement within a rule
- Mappings are computed once in Pass A
- Pass B reuses mappings for consistency

### Case-Insensitive Matching (Default)
- Uses culture-invariant comparison
- "IBAN123" and "iban123" both match and are replaced
- Original case from mapping is used for replacement

### Text-Only Cascade
- Cascade only applies to text nodes (Text, CDATA, SignificantWhitespace)
- Attributes are not scanned for cascade replacements
- Selector targets (text or attribute) are anonymized first, then cascade applies

### Multi-Rule Support
- Each rule maintains its own replacement mapping
- Rules applied in config order
- Later rules see text already modified by earlier cascade rules

### Performance Optimization
- Two-pass only when cascade rules exist
- Single-pass for non-cascade rules (no performance impact)
- Regex patterns compiled for efficiency
- Parallel file processing preserves performance

## Example Usage

### Configuration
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

### Input
```xml
<root>
  <account>
    <iban>DE89370400440532013000</iban>
    <description>Account IBAN: DE89370400440532013000</description>
  </account>
  <transaction>
    <from>DE89370400440532013000</from>
    <memo>Transfer from de89370400440532013000</memo>
  </transaction>
</root>
```

### Output
```xml
<root>
  <account>
    <iban>419e38b4...5508ac</iban>
    <description>Account IBAN: 419e38b4...5508ac</description>
  </account>
  <transaction>
    <from>419e38b4...5508ac</from>
    <memo>Transfer from 419e38b4...5508ac</memo>
  </transaction>
</root>
```

### Report Output
```
=== Replacement Mappings ===

Rule: anonymize_iban
  'DE89370400440532013000' → '419e38b40d15efbf35940f802fc128f4d608bc84c209f19069e59dd5be5508ac'
```

## Testing

All existing tests pass (35/35), confirming no regressions.

Manual testing confirmed:
- ✅ Cascade replaces all occurrences in text nodes
- ✅ Same original maps to same replacement
- ✅ Case-insensitive matching works correctly
- ✅ Case-sensitive mode only replaces exact matches
- ✅ Multiple rules work together correctly
- ✅ Non-cascade rules still work as before
- ✅ Replacement mappings displayed in report
- ✅ Parallel processing consolidates mappings

## Edge Cases Handled

1. **Duplicate originals at selectors**: Only one mapping created
2. **Multiple rules with overlapping values**: Each rule maintains separate mappings
3. **Empty/null values**: Skipped in mapping phase
4. **Case variations**: Case-insensitive mode handles all variations
5. **Overlapping matches**: Longer strings matched first
6. **Special regex characters**: All patterns are escaped

## Performance Impact

- **No cascade rules**: Single-pass processing (no performance impact)
- **With cascade rules**: Two-pass processing per file
  - Pass A: Lightweight (no writing)
  - Pass B: Same as original single pass + regex replacement
  - Overall: ~1.5-2x processing time for files with cascade rules
  - Parallel processing still effective across files

## Backward Compatibility

- ✅ All existing configurations work without changes
- ✅ Cascade is opt-in (default: false)
- ✅ No breaking changes to API or configuration schema
- ✅ All existing tests pass

