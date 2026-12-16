# Update Apprenticeship with SteamCMD

[Apprenticeship on Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=3856705467) uses Workshop ID `3856705467` for Kenshi (app ID `233860`).
The [README](../README.md) links to the build used for the current upload. The owner uploads manually. GitHub promotions and Steam updates are separate.

## Prepare the files

1. Download the chosen build's mod ZIP from [GitHub releases](https://github.com/Meitou-Modding-Ecosystem/Apprenticeship/releases).
   Check the build identifier as several beta builds can share a version number.
2. Extract the ZIP into a clean folder. The example below uses `C:\Workshop\Apprenticeship-030`.
3. Check that the folder named by `contentfolder` contains the DLL and `meitou.json` directly. Check the version in the manifest.
   If SteamCMD reports "Build for workshop item has no content", check this path first.

```text
C:\Workshop\Apprenticeship-030\
    update.vdf
    Apprenticeship\
        Apprenticeship.dll
        Apprenticeship.mod
        Apprenticeship.pdb
        meitou.json
```

Save this as `update.vdf` beside the mod folder. In Notepad, select **All files** so the filename ends in `.vdf`.
For each new upload, update the folder paths and change note. Keep the published file ID unchanged.

```text
"workshopitem"
{
    "appid"           "233860"
    "publishedfileid" "3856705467"
    "contentfolder"   "C:/Workshop/Apprenticeship-030/Apprenticeship"
    "changenote"      "v0.3.0 - Group teaching, configurable student limits, shared teaching bonuses, same-machine teaching, Work For Cats support and animal teaching fix."
}
```

## Upload and verify

Open SteamCMD and sign in with the account that owns the item. At the Steam prompt, run the following command when ready to publish.

```text
workshop_build_item C:\Workshop\Apprenticeship-030\update.vdf
```

Wait for success and check the [change notes](https://steamcommunity.com/sharedfiles/filedetails/changelog/3856705467).
The VDF omits the description. Edit it separately on Steam using [the BBCode](workshop.md) and check that the source link appears at the bottom.
