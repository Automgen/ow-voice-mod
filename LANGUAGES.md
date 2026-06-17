# Multi-Language Support Guide

## Overview

The OW Voice Mod now supports multiple languages! Voice files are organized by language code in the `Assets` folder.

## How It Works

### Language Detection

Languages are detected automatically by folder structure:
- Files in `Assets/Finished Files/` or any path without a language code prefix → **English (en)**
- Files in `Assets/fr/Finished Files/` → **French (fr)**
- Files in `Assets/es/Finished Files/` → **Spanish (es)**
- Files in `Assets/pt-BR/Finished Files/` → **Portuguese Brazil (pt-BR)**

### Language Code Format

Language codes follow ISO 639-1 standard:
- **Two-letter codes**: `en`, `fr`, `es`, `de`, `it`, `ja`, `ko`, `ru`, `zh`, etc.
- **Region codes** (optional): `pt-BR`, `zh-CN`, `zh-TW`, `es-MX`, etc.

The mod recognizes language codes matching the pattern: `^[A-Za-z]{2}(-[A-Za-z]{2})?$`

### Language Priority (Fallback Chain)

When playing dialogue, the mod attempts to load audio in this order:

1. **Selected language** (from mod config)
   - If language is set to `fr`, loads from `Assets/fr/...`
2. **English (en)** - default fallback
   - If French not found, loads from `Assets/Finished Files/...`
3. **Any available language**
   - If English not found either, loads from any language pack available

## Adding a New Language

### Step 1: Create Language Directory Structure

Create a new directory following the existing structure:

```
OWVoiceMod/Assets/
├── Finished Files/          (English - existing)
│   ├── Annona/
│   ├── Arkose/
│   ├── Bells/
│   ├── etc...
│
└── [LANGUAGE_CODE]/         (New language)
    └── Finished Files/      (MUST match English structure)
        ├── Annona/
        ├── Arkose/
        ├── Bells/
        └── etc...
```

### Step 2: Copy and Record Voice Files

**Important**: Keep the exact same directory structure and filenames as English files.

Example for French:
```
Assets/fr/Finished Files/Annona/CT_EscapePod_CrashSiteRecording_23.ogg
Assets/fr/Finished Files/Annona/CT_EscapePod_CrashSiteRecording_24.ogg
Assets/fr/Finished Files/Annona/CT_Quantum_EntanglementHint2.ogg
... (all same names as Assets/Finished Files/Annona/)
```

### Step 3: Update Language Config

Edit `OWVoiceMod/default-config.json`:

```json
"language": {
    "title": "Voice Language (e.g., en, fr, es, pt-BR)",
    "type": "text",
    "value": "fr"
}
```

Change `"value": "fr"` to your new language code.

### Step 4: Rebuild Mod

```powershell
cd OWVoiceMod
dotnet build OWVoiceMod.csproj
```

### Step 5: Launch and Test

1. Start Outer Wilds with the mod enabled (OWML Mod Manager)
2. Listen to any dialogue
3. Check OWML console for logs:
   - `Found audio for ... (lang=fr)` → Success!
   - `Found audio for ... (lang=en)` → Fallback to English (French file missing)

## Example: Adding French

### Full French Pack Example

```
Assets/
└── fr/
    ├── Finished Files/
    │   ├── Annona/
    │   │   ├── CT_EscapePod_CrashSiteRecording_23.ogg
    │   │   ├── CT_EscapePod_CrashSiteRecording_24.ogg
    │   │   └── CT_EscapePod_CrashSiteRecording1.ogg
    │   ├── Arkose/
    │   │   ├── CT_Quantum_PrisonerDoor_11.ogg
    │   │   └── CT_Quantum_PrisonerDoor_12.ogg
    │   ├── Bells/
    │   │   └── CT_EscapePod_PathToCity_12.ogg
    │   └── ... (all other voice folders)
    └── credits.xml (optional - French credits for end-game)
```

## Adding Credits (Optional)

To support language-specific credits in the end-game credits sequence:

1. Create `Assets/[LANGUAGE]/credits.xml`
2. The mod will automatically load the language-specific credits
3. If not found, falls back to `Assets/Finished Files/credits.xml` (or `Assets/credits.xml`)

Example:
```
Assets/
├── credits.xml              (English default)
└── fr/
    └── credits.xml          (French-specific)
```

## Partial Language Packs

You **don't** need to translate every single dialogue! The mod supports partial packs:

**Scenario**: You only want to translate character conversations (not sign readings):

```
Assets/fr/Finished Files/
├── Annona/           (characters - fully translated)
│   ├── CT_*.ogg
│   └── ... all files
└── (no other folders needed)
```

The mod will:
1. Load French versions from `fr/Finished Files/Annona/`
2. Fall back to English for all other categories not in `fr/`

## Supported File Formats

- **OGG Vorbis** (.ogg) - Recommended, excellent compression
- **WAV** (.wav) - Uncompressed, larger file sizes
- **MP3** (.mp3) - Supported but not recommended (licensing issues)

## Available Languages (Auto-Detected)

When the mod starts, it logs available languages to the OWML console:

```
Available languages: en, es, fr, pt-BR
```

If you add a new language folder and rebuild, it will appear in this list.

## Troubleshooting

### "Couldn't find audio for [name] (lang=fr)"

**Cause**: File doesn't exist in `Assets/fr/` and not in English either.

**Solution**:
1. Check that filename exactly matches English version (case-insensitive internally)
2. Verify folder structure mirrors `Assets/Finished Files/`
3. Ensure file is placed in correct subfolder (e.g., `Annona/`, not `Finished Files/`)

### Audio loads but uses wrong language

**Cause**: Config not updated or not reloaded.

**Solution**:
1. Edit `default-config.json` and verify `"value": "[LANGUAGE]"`
2. Rebuild the mod
3. Restart Outer Wilds completely (not just reload scene)

### No language-specific audio loads

**Cause**: Language code format is wrong.

**Solution**:
- Only alphanumeric codes: `en`, `fr`, `es`, `pt-BR`
- NOT `French`, `FRENCH_PACK`, `voice_fr`, etc.
- Check OWML console for: `Available languages: ...`

## Language Packs Maintained by Community

Check the mod page on GitHub for community-created language packs:
- [Spanish (es)](../assets/lang-packs/spanish)
- [Portuguese (pt-BR)](../assets/lang-packs/portuguese-br)
- [German (de)](../assets/lang-packs/german)
- (Add your language pack here!)

## Contributing a New Language Pack

1. Create your translations in `Assets/[LANG]/Finished Files/` with same structure
2. Fork the repo and create a branch: `feat/lang-[LANGUAGE]`
3. Submit a PR with your language pack
4. Include a `README` for your language (any special instructions, credits, etc.)

---

**Questions?** Check the main [README.md](README.md) or open an issue on GitHub.

