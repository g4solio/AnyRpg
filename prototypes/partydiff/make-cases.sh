#!/usr/bin/env bash
# Makes the eight cases of the prototype from the rulebooks of this repository, as they are on this commit.
# Each case is a folder:
#   before/ and after/   whole copies of a rulebook, one edit apart
#   party/               the characters, read with before/
#   party-after/         when there is one: the same characters once the edit gave them something, read with after/
#   case.md              the title partydiff prints, then what to look for (partydiff never prints that part)
#   edit.diff            the edit, as `diff -ru` shows it
# Run it from anywhere: bash prototypes/partydiff/make-cases.sh [<cases folder>]
# It replaces the cases folder entirely. The edits are written below, one block per case, so each can be read and redone.
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
repo="$(cd "$here/../.." && pwd)"
cases="${1:-$here/cases}"
party="$here/party"

rm -rf "$cases"
mkdir -p "$cases"

# A case: its folder, a copy of the rulebook as before and after, and the party.
start() { # start <folder> <rulebook> <party>
  local dir="$cases/$1"
  mkdir -p "$dir"
  cp -r "$repo/rules/$2" "$dir/before"
  cp -r "$repo/rules/$2" "$dir/after"
  cp -r "$party/$3" "$dir/party"
  echo "rules/$2" > "$dir/rules.txt"
}

# Changes line <n> of a file, and fails if the line is not the one expected: the case would test something else.
change_line() { # change_line <file> <n> <expected> <new>
  local actual
  actual="$(sed -n "${2}p" "$1" | tr -d '\r')"
  if [ "$actual" != "$3" ]; then
    echo "$1, line $2 is '$actual', not '$3'" >&2
    exit 1
  fi
  local tmp="$1.tmp"
  # BINMODE=3 keeps the line ends as they are: a file checked out on Windows can end its lines with \r\n.
  awk -v BINMODE=3 -v n="$2" -v text="$4" 'NR == n { print text (/\r$/ ? "\r" : ""); next } { print }' "$1" > "$tmp"
  mv "$tmp" "$1"
}

# Gives every character of the party one more layer, at the end of its layers.
give_everyone() { # give_everyone <case folder> <layer>
  mkdir -p "$1/party-after"
  for file in "$1"/party/*.yml; do
    awk -v BINMODE=3 -v layer="$2" '
      /^layers:/ { inside = 1; print; next }
      { cr = /\r$/ ? "\r" : "" }
      inside && !/^  - / { print "  - " layer cr; inside = 0 }
      { print }
      END { if (inside) print "  - " layer cr }' "$file" > "$1/party-after/$(basename "$file")"
  done
}

# The title partydiff prints, and what to look for, which it does not print.
describe() { # describe <case folder> <title> <look for>
  printf '# %s\n\nLook for: %s\n' "$2" "$3" > "$cases/$1/case.md"
}

# 1. A new item of the table, given to everyone.
start 01-gauntlets dnd5e dnd5e
mkdir -p "$cases/01-gauntlets/after/homebrew"
cat > "$cases/01-gauntlets/after/homebrew/items.yml" <<'YAML'
# Homebrew of the Friday table. Copied from Shield in equipment/armor.yml, then changed.
name: Gauntlets of the Brawler
about:
  Rarity: Uncommon
  Attunement: No
sheet:
  MeleeAttack: { add: 1 }
features:
  Gauntlets of the Brawler: +1 to hit with melee weapons.
YAML
give_everyone "$cases/01-gauntlets" "Gauntlets of the Brawler"
describe 01-gauntlets "Gauntlets of the Brawler: a new item, given to everyone" \
  "Pip's rapier stays the same, and why (the branch FinesseAttack took)."

# 2. A number of the book changed in place.
start 02-chain-mail-17 dnd5e dnd5e
change_line "$cases/02-chain-mail-17/after/equipment/armor.yml" 84 "  ArmorBase: { at_least: 16 }" "  ArmorBase: { at_least: 17 }"
describe 02-chain-mail-17 "Chain Mail gives 17, not 16" \
  "AC +1 on Borin and Maren; Pip and Ilwen do not change."

# 3. The big one: a value nearly every rule reads.
start 03-proficiency-3 dnd5e dnd5e
change_line "$cases/03-proficiency-3/after/base.yml" 40 "  Proficiency: floor(2 + (Level - 1) / 4)" "  Proficiency: floor(3 + (Level - 1) / 4)"
describe 03-proficiency-3 "Proficiency starts at 3, not 2" \
  "one cause, then the values that read Proficiency, folded with a count; 15 lines or fewer per character."

# 4. Words only: a new spell of the table, copied from Fire Bolt.
start 04-frost-spark dnd5e dnd5e
mkdir -p "$cases/04-frost-spark/after/homebrew"
cat > "$cases/04-frost-spark/after/homebrew/spells.yml" <<'YAML'
# Our table's spells. Copied from Fire Bolt in spells/cantrips.yml, then changed.
name: Frost Spark
groups: Wizard Cantrip
brings: Cantrip Dice
about:
  School: Evocation
  Casting Time: 1 action
  Range: 60 feet
  Components: V, S
  Duration: Instantaneous
features:
  Frost Spark: A creature in range makes a Constitution saving throw. On a failure it takes {CantripDice}d6 cold damage, and its speed drops by 10 feet until the start of your next turn.
YAML
describe 04-frost-spark "Frost Spark: a new cantrip, copied from Fire Bolt" \
  "no number moves; where it is offered (Wizard 1, High Elf, Pact of the Tome) and that the Sorcerer is left out; Ilwen's two open choices offer 15, not 14."

# 5. A change nobody in the party has.
start 05-circle-of-the-land dnd5e dnd5e
change_line "$cases/05-circle-of-the-land/after/classes/circle-of-the-land.yml" 9 "      DruidCantrips: { add: 1 }" "      DruidCantrips: { add: 2 }"
describe 05-circle-of-the-land "Circle of the Land with Druid 2 adds 2 cantrips, not 1" \
  "nobody in the party has it, said loudly; where it is offered; 'Bonus Cantrip' still says 'one more'."

# 6. A typo that loads with no mistake.
start 06-fighting-styl dnd5e dnd5e
change_line "$cases/06-fighting-styl/after/fighting-styles.yml" 11 "groups: Fighting Style" "groups: Fighting Styl"
describe 06-fighting-styl "fighting-styles.yml, line 11 retyped" \
  "Borin's file no longer loads, in the engine's words; Fighter 1 and Champion with Fighter 10 no longer offer Defense Fighting Style; Paladin 2 and Ranger 2, which name it, still do."

# 7. A house rule written add-only, with parts.
start 07-max-hit-points dnd5e dnd5e
mkdir -p "$cases/07-max-hit-points/after/homebrew"
cat > "$cases/07-max-hit-points/after/homebrew/house-rules.yml" <<'YAML'
# House rules of the Friday table.
# Every level gives the whole hit die: a layer with parts, added to every character.
name: Max Hit Points
with:
  Cleric 1:
    sheet:
      HP: 3 * ClericLevel
  Fighter 1:
    sheet:
      HP: 4 * FighterLevel
YAML
give_everyone "$cases/07-max-hit-points" "Max Hit Points"
describe 07-max-hit-points "Max Hit Points: every level gives the whole hit die" \
  "Borin HP 44 -> 60, with both steps that give his first level's die; Pip has the rule and does not change."

# 8. The other game: no word of the tool is about D&D.
start 08-couriers-river-folk couriers couriers
change_line "$cases/08-couriers-river-folk/after/homelands.yml" 12 "  Charm: { add: 1 }" "  Charm: { add: 2 }"
describe 08-couriers-river-folk "River Folk get 2 Charm, not 1" \
  "the tool runs unchanged; the courier (Hill Folk) does not change; River Folk is offered by Base, Homeland."

# The edit of each case, as a reviewer reads it. diff exits 1 when the folders differ, which they always do.
for dir in "$cases"/*/; do
  (cd "$dir" && { diff -ruN before after || true; } > edit.diff
   if [ -d party-after ]; then { diff -ruN party party-after || true; } >> edit.diff; fi)
done

echo "made $(ls "$cases" | wc -l) cases in $cases"
