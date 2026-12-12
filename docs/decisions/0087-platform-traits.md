<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0087: Platform differences are traits

Status: Accepted

## Context

Eight places in the App asked `OperatingSystem.IsMacOS()`, each for a reason of its own: which folder settings go in, whether the app outlives its window, the menus, the caret's keys, the pan cursor. The owner asked whether a base implementation with an override per platform, and per OS version, would be easier to maintain. There's little that differs so far, but M8 to M11 are likely to add more.

## Decision

- **`PlatformTraits` holds every simple difference** (`Hosting/PlatformTraits.cs`): an immutable record with an instance for Windows, macOS and Linux, and `Current` for the one the app is running on. A trait is named after what differs (`KeepsRunningWithoutWindow`), not after the platform.
- **Nothing else asks which OS this is.** Code takes the traits, or one of them, so tests can run any platform's behaviour anywhere.
- **Different behaviour, not just a different value,** gets an interface or base class with an implementation per platform, chosen once at startup through DI. It's added when something first needs it. Nothing does yet.
- **Ask for the feature first.** `MacOSDocumentEdited` looks at whether Avalonia hands out an `NSWindow`, not at the OS.
- **OS versions** are checked only in those same two places, with a comment naming the bug or the missing feature.
- **Core, Imaging and Docking** have no platform checks, and stay that way.

## Alternatives

- **A base class per platform with everything in it:** what the owner suggested. With six values and no different behaviour, it would be three classes of overridden properties, which the record gives with less code and no inheritance.
- **`#if` per platform:** needs a build per OS, and a mistake in one platform's code only shows when that one is built.
- **Leaving the checks where they are:** fine at eight, but each new one makes "what's different on a Mac?" harder to answer.

## Consequences

- One file answers what's different on each platform.
- Adding a difference means naming it, which is a little more work than an `if`.
