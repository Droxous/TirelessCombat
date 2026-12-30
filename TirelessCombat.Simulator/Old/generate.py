#!/usr/bin/env python3
"""Writes Settings.cs: the names of all features and the settings of all jobs of Wrath Combo, as they come after installing.
Run it from the folder of the repository after its job files have changed."""
import pathlib
import re

ROOT = pathlib.Path('TirelessCombat/Combos')
JOBS = 'WAR DRK GNB PLD MNK DRG NIN SAM RPR VPR BRD MCH DNC BLM SMN RDM PCT WHM SCH AST SGE BLU'.split()


def read(path):
    text = (ROOT / path).read_text('utf-8-sig')
    text = re.sub(r'/\*.*?\*/', '', text, flags=re.S)
    return re.sub(r'(?m)(^|\s)//.*$', '', text)


def split(text):
    """The parts between the commas that aren't inside of brackets."""
    parts, depth, start = [], 0, 0
    for i, c in enumerate(text):
        if c in '([{':
            depth += 1
        elif c in ')]}':
            depth -= 1
        elif c == ',' and depth == 0:
            parts.append(text[start:i].strip())
            start = i + 1
    return [*parts, text[start:].strip()]


def fields(job):
    config = read(f'PvE/{job}/{job}_Config.cs')
    for kind, body in re.findall(r'(?:public|internal)\s+static\s+(?:readonly\s+)?(User\w+)\s([^;]*);', config):
        for name, value in re.findall(r'(\w+)\s*=\s*(?:new\s*(?:User\w+)?|new)\s*\(((?:[^()]|\([^()]*\))*)\)', body):
            arguments = split(value)
            default = ', '.join(arguments[1:])
            if kind == 'UserInt':
                default = f'(int)({default})' if default else ''
            yield f'public static readonly {kind} {name} = new({default});'
    for name, value in re.findall(r'(\w+DifficultyListSet)\s*=\s*ContentCheck\.ListSet\.(\w+)', config):
        yield f'public const Data.ContentCheck.ListSet {name} = Data.ContentCheck.ListSet.{value};'
    for body in re.findall(r'(?:public|internal)\s+enum\s+\w+[^{]*\{[^}]*\}', config):
        yield 'public ' + re.sub(r'\s+', ' ', body[body.index('enum'):])
    for body in re.findall(r'(?:public|internal)\s+const\s+\w+\s[^;]*;', config):
        yield 'public ' + re.sub(r'\s+', ' ', body[body.index('const'):])


def main():
    presets = read('CustomComboPreset.cs')
    names = re.findall(r'(?m)^\s*(\w+)\s*=\s*(-?\d+)\s*,', presets[presets.index('enum Preset'):])
    lines = ['// Made by generate.py from the files of Wrath Combo.', 'using WrathCombo.CustomComboNS.Functions;', 'using static WrathCombo.Combos.PvE.All.Enums;', '', 'namespace WrathCombo.Combos', '{',
             '    internal enum Preset', '    {', *(f'        {name} = {value},' for name, value in names), '    }', '}', '', 'namespace WrathCombo.Combos.PvE', '{']
    for job in JOBS:
        lines += [f'    internal partial class {job}', '    {', '        internal static class Config', '        {',
                  *(f'            {field}' for field in dict.fromkeys(fields(job))), '        }', '    }', '']
    pathlib.Path('TirelessCombat.Simulator/Old/Settings.cs').write_text('\n'.join([*lines[:-1], '}', '']))


main()
