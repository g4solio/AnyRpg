#!/usr/bin/env bash
# Criterion 6: the code of partydiff holds no word of the D&D rules. Prints each hit; exits 1 if any.
# The words: names of values, layers, classes, races and items of rules/dnd5e that a game-specific tool would name.
set -uo pipefail
words='proficien|armou?r|\bAC\b|\bHP\b|hit ?points?|spell|cantrip|wizard|cleric|fighter|rogue|druid|paladin|ranger|sorcerer|warlock|barbarian|bard|monk|dwarf|\belf\b|halfling|gnome|\borc\b|tiefling|dragon|strength|dexterity|constitution|intelligence|wisdom|charisma|saving ?throw|\bsave\b|attack|damage|weapon|melee|finesse|feat\b|d20|dnd|\b5e\b|initiative|gauntlet|chain mail|frost|circle|fighting|borin|maren|ilwen|pip\b'
hits=$(grep -rniE "$words" --include='*.cs' --include='*.csproj' partydiff/ | grep -v '/bin/\|/obj/')
if [ -n "$hits" ]; then echo "$hits"; exit 1; fi
echo "No D&D word in partydiff/*.cs or *.csproj ($(ls partydiff/*.cs | wc -l) files, $(cat partydiff/*.cs | wc -l) lines)."
