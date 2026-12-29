# Drag'n Wash Setup Guide

Drag'n Wash is for adults only (18+). This is also true when `adult_content` is off.
This project is not official. You must own the game.

## Status

The game mod is not released yet. For now, you can only generate and host a game.

## Install the APWorld

1. Install [Archipelago](https://github.com/ArchipelagoMW/Archipelago/releases) 0.6.8 or later.
2. Double-click `dragnwash.apworld`.
3. Restart the Archipelago Launcher.

## Create your options file

1. Click `Generate Template Options` in the Launcher.
2. Open the `Players/Templates` folder.
3. Copy `Drag'n Wash.yaml` to the `Players` folder.
4. Change your name and your options.

## Host settings

The person who generates the game can change this value in `host.yaml`:

```yaml
dragnwash_options:
  minimum_clean_percent_step: 5
```

Archipelago raises a smaller `clean_percent_step` to this value.
