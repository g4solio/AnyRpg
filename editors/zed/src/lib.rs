//! Tells Zed how to start the language server of AnyRpg: the console program, as
//! `anyrpg lsp <rulebook folder> [character file or folder ...]`.
//!
//! The settings of the folder Zed has open say the program and its folders, under `lsp`, `anyrpg`, `binary`:
//! `path` is the program, and `arguments` what it takes. Nothing here knows a rulebook: the program does the work.

use zed_extension_api::{self as zed, settings::LspSettings, LanguageServerId, Result};

struct AnyRpg;

impl zed::Extension for AnyRpg {
    fn new() -> Self {
        AnyRpg
    }

    fn language_server_command(
        &mut self,
        language_server_id: &LanguageServerId,
        worktree: &zed::Worktree,
    ) -> Result<zed::Command> {
        let binary = LspSettings::for_worktree(language_server_id.as_ref(), worktree)
            .ok()
            .and_then(|settings| settings.binary);

        // With no path in the settings, the program is looked for where the shell looks for one.
        let command = binary
            .as_ref()
            .and_then(|binary| binary.path.clone())
            .or_else(|| worktree.which("anyrpg"))
            .ok_or_else(|| {
                "anyrpg was not found. Say where it is in the settings: lsp, anyrpg, binary, path.".to_string()
            })?;

        // The folders are of one game, so nothing is guessed: a folder with no settings for it is not checked.
        let args = binary
            .as_ref()
            .and_then(|binary| binary.arguments.clone())
            .ok_or_else(|| {
                "anyrpg was not told its folders. Say them in the settings: lsp, anyrpg, binary, arguments, \
                 like [\"lsp\", \"rules/dnd5e\", \"characters/dnd5e\"]."
                    .to_string()
            })?;

        let env = binary
            .and_then(|binary| binary.env)
            .unwrap_or_default()
            .into_iter()
            .collect();

        Ok(zed::Command { command, args, env })
    }
}

zed::register_extension!(AnyRpg);
