<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Reserved features and open questions

Part of the architecture docs. Section numbers are shared by all of them; [ARCHITECTURE.md](../ARCHITECTURE.md) says which file has which.

## 18. Reserved features (hooks only, no design)

Colour is built in M2b (ADR 0036). Plugins have a milestone (M9, ADRs 0032 and 0046) and stay a hook until it starts. The owner doesn't plan opacity, blend modes or text attributes for the base app.

| Feature | Hook that exists now | Not built |
|---|---|---|
| Animation | The document holds a list of frames (exactly one); everything works on the active frame | Frame UI, timeline, playback, export |
| Text attributes | `Attributes` on Cell, always none; for plugins only (ADR 0036) | Bold, underline and the rest, in the model, the file format and the renderer |
| Per-cell alpha | `Alpha` on Cell | Alpha compositing, alpha eraser |
| Layer opacity / blend modes | Fields on Layer; compositing goes through one policy object | Any mode other than normal |
| Plugins (M9) | Tools, importers, exporters and actions use interfaces and DI registries | Loading external assemblies, sandboxing, plugin API versioning |
| Wide characters | `CharWidth` service; one-column grid | Double-width cells |

If implementing something would require making a reserved feature real, stop and ask.

## 23. Open questions

Ask the owner about each of these at the milestone that needs it.

| Question | Needed by |
|---|---|
| How the canvas marks a cell whose glyph is missing from the document's font. *Decided in 1.3:* draw it with a fallback font and flag the cell as an error. *Still open:* what the flag looks like and how the user is warned. *The owner's lean (after 3.1):* a character borrowed from another font, such as braille, which no bundled font has, isn't flagged on the canvas but is warned about some other way, since it may look different on another computer or after export | M8 (UI Pass) |
| Charset policy. *Decided in 1.5:* per document, Unicode or ASCII only (§6, ADR 0016). *Decided in 1.6:* new documents default to ASCII only, chosen in the New dialog. *Still open:* the document options that switch it later | The owner's UI design |
| Should selection changes count as undo steps? *Decided in 4.1:* yes, but they don't make the document unsaved (ADR 0055) | M4 |
| Default ramp(s) to ship. *Decided in M3's planning:* Standard, Standard Alphanumerical, Fine, Blocks and Braille, each painting an empty cell at intensity 0 (ADR 0045) | M3 |
| What a soft background eraser does, since a background colour has no intensity to lower. 3.4 built soft and hard text erasers and a hard background eraser (ADR 0050). *Parked on 2026-11-24:* not built in M5; looked at again with M8's idea for erasing text and backgrounds separately | M8 |
| Exact behavior of each tool | That tool's milestone |
| Big-text font format (FIGlet?), and which fonts can legally be bundled. *Left out of M5 on 2026-11-24:* text from online generators already pastes in, and too few FIGlet fonts are clearly licensed to bundle; parked as a plugin idea | M9 |
| How plugins are written (.NET assemblies, which run with the user's full permissions, or a scripting language), what they can add, and how they're licensed (the GPL likely covers an in-process plugin unless the project grants an exception, which is easiest before accepting outside code) | M9; the license before accepting outside code |
| How to flag wide characters visually | When Unicode input is allowed |
| When the owner's UI design will arrive. *Decided 2026-12-02:* it comes as Penpot files, which Claude Code reads through Penpot's MCP server (ROADMAP, "Parallel track") | Any time |
