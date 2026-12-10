# Agent instructions

A [MeitouClient](https://github.com/Meitou-Modding-Ecosystem/MeitouClient) code mod repo in the Meitou-Modding-Ecosystem org. GPL-3.0-or-later.
`CLAUDE.md` is canonical; keep `AGENTS.md` identical. Everything above `## This repo

- KenZzz (`KenZzz/`, mod id `kenzzz`, slug `kenzzz`; docs `docs/kenzzz.md`): sleep needs, a clean-room mod. Never copy text, numbers or files
  from the Workshop mod NeedSleep (3763358143): its description is the only source, for ideas. Pure code, no records (`KenZzz.mod` ships empty).
  No frameworks: `engine` follows the newest upstream tag (`engine-update.yml`).
- Status effects follow the shared convention (MeitouClient `docs/modding-status-effects.md`): ids `kenzzz.<effect>`, amounts in `Terms`
  only, other mods' effects read by id, never an assembly reference.
