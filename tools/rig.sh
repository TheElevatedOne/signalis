#!/usr/bin/env bash
# Test rig. Runs a private copy of SIGNALIS with MelonLoader and the freshly built mods, without touching the
# installed game, its Proton prefix, its saves or the desktop: the game gets its own directory (a reflink copy, saves
# included), its own prefix, no sound device and an offscreen gamescope. The Steam client must be running (the game's
# DRM asks it), and Steam shows the game as running during a test.
#
#   tools/rig.sh run    [options]      start, wait until the test mode is done, stop, collect the results
#   tools/rig.sh start  [options]      only start
#   tools/rig.sh wait   [SECONDS]      until the test writes DONE, the game is gone or SECONDS (600) are over
#   tools/rig.sh stop                  stop the game and collect the results under .rig/runs/<time>-<label>/
#   tools/rig.sh x ARGS...             xdotool on the rig's own X display (keyboard, mouse)
#   tools/rig.sh shot FILE.png         screenshot of the game
#   tools/rig.sh status | pid | setup [--refresh]
#
# Options:
#   --mods "DIR ..."  the mods to build and install (directories of this repo; default: all of them)
#   --bare            no mods, only MelonLoader (the first launch, which generates MelonLoader/Managed)
#   --size WxH        resolution (default 1920x1080)
#   --test MOD:NAME   test mode of one mod (Mode in its [<Name>_Test] preferences); results in
#                     UserData/<name>test/results.txt of the rig's game copy
#   --save DIR        use the save folder DIR instead of the snapshot of the real one
#   --set MOD:Section.Key=Value    entry of a mod's preferences; can be repeated
#   --env K=V         environment variable for the game; can be repeated
#   --args "..."      command line arguments for the game
#   --window          a window on workspace 9 instead of the offscreen gamescope
#   --label NAME, --seconds N (time limit)
set -euo pipefail

ROOT=$(cd "$(dirname "$0")/.." && pwd)
RIG=${SIGNALIS_RIG:-$ROOT/.rig}
STEAM=$HOME/.local/share/Steam
GAME=${GAME_DIR:-$STEAM/steamapps/common/SIGNALIS}
PROTON=${SIGNALIS_PROTON:-$STEAM/compatibilitytools.d/GE-Proton11_11}
DATA=drive_c/users/steamuser/AppData/LocalLow/rose-engine/SIGNALIS
WORKSPACE=${SIGNALIS_WORKSPACE:-9}
APPID=1262350
RUNTIME=$STEAM/steamapps/common/SteamLinuxRuntime_4
# An unpacked MelonLoader for the game (MelonLoader/ and version.dll): Thunderstore's MelonLoader_Signalis pack.
MELON_SRC=${MELON_SRC:-$ROOT/.tools/melon/pack}
OUT=$RIG/out
# The rig's copy of the game, and what MelonLoader keeps in it.
G=$RIG/game-melon
MODS=$G/Mods
USERDATA=$G/UserData
LOG=$G/MelonLoader/Latest.log

die() { echo "rig: $*" >&2; exit 1; }

# The mods of this repo: every directory with a thunderstore.conf.
all_mods() {
    local f
    for f in "$ROOT"/*/thunderstore.conf; do [ -f "$f" ] && basename "$(dirname "$f")"; done
    return 0
}

# mod_name DIR: the mod's name (NAME in its thunderstore.conf), which is also the name of its DLL and preferences.
mod_name() {
    [ -f "$ROOT/$1/thunderstore.conf" ] || die "no mod in $ROOT/$1"
    sed -n 's/^NAME=//p' "$ROOT/$1/thunderstore.conf"
}

# results DIR: where that mod's test mode writes.
results() {
    local name
    name=$(mod_name "$1")
    echo "$USERDATA/${name,,}test/results.txt"
}

# The results file of the run's test, if it has one.
run_results() { sed -n 's/^results=//p' "$RIG/run.info" 2>/dev/null; }

setup() {
    mkdir -p "$RIG" "$OUT"
    if [ "${1:-}" = --refresh ] || ! cmp -s "$GAME/GameAssembly.dll" "$G/GameAssembly.dll"; then
        echo "copying the game"
        [ -f "$MELON_SRC/version.dll" ] || die "no MelonLoader in $MELON_SRC"
        rm -rf "${G:?}"
        mkdir -p "$G"
        # Reflinks: the copy takes no space, and nothing written in the rig reaches the installed game. Whatever mod
        # loader the installed game has stays out of the copy.
        local f
        for f in "$GAME"/*; do
            case $(basename "$f") in BepInEx|dotnet|winhttp.dll|doorstop_config.ini|MelonLoader|Mods|Plugins|UserData|UserLibs|version.dll) ;; *) cp -a --reflink=auto "$f" "$G/" ;; esac
        done
        cp -a --reflink=auto "$MELON_SRC/MelonLoader" "$MELON_SRC/version.dll" "$G/"
    fi
    if [ "${1:-}" = --refresh ] || [ ! -d "$RIG/snapshot" ]; then
        rm -rf "${RIG:?}/snapshot"
        cp -a "$GAME/SIGNALIS_Data/save" "$RIG/snapshot"
    fi
}

# Wine without the services that give it the computer's own controllers and HID devices.
prepare_prefix() {
    [ -f "$RIG/pfx/ready" ] && return
    echo "creating the prefix"
    mkdir -p "$RIG/pfx"
    export WINEPREFIX=$RIG/pfx GAMEID=0 STORE=none PROTONPATH=$PROTON UMU_RUNTIME_UPDATE=0 SteamAppId=0 SteamGameId=0
    umu-run reg add 'HKLM\System\CurrentControlSet\Services\winebus' /v Start /t REG_DWORD /d 4 /f > "$RIG/prefix.log" 2>&1
    WINEPREFIX=$RIG/pfx "$PROTON/files/bin/wineserver" -k 2>/dev/null || true
    sleep 2
    touch "$RIG/pfx/ready"
}

# prepare_save DIR WIDTH HEIGHT: the saves are put back before every run, windowed at the rig's size.
prepare_save() {
    local s
    rm -rf "${G:?}/SIGNALIS_Data/save"
    cp -a "$1" "$G/SIGNALIS_Data/save"
    for s in "$G"/SIGNALIS_Data/save/*/settings.ini; do
        [ -f "$s" ] || continue
        sed -i -e "s/^resolutionw=.*/resolutionw=$2/" -e "s/^resolutionh=.*/resolutionh=$3/" -e "s/^fullscreen=.*/fullscreen=false/" "$s"
    done
}

# set_config MOD:Section.Key=Value: an entry of a mod's preferences (UserData/<Name>.cfg, TOML). The table of the
# section General is "<Name>", the others are "<Name>_<Section>". MelonLoader reads the entry when the mod creates it
# and writes the rest of the file itself.
set_config() {
    local mod=${1%%:*} name
    [ "$mod" != "$1" ] || die "--set and --test want MOD:..., got '$1'"
    name=$(mod_name "$mod")
    mkdir -p "$USERDATA"
    python3 -I - "$USERDATA/$name.cfg" "$name" "${1#*:}" <<'EOF'
import os, re, sys
path, mod, spec = sys.argv[1:]
name, value = spec.split("=", 1); section, key = name.split(".", 1)
section = mod if section == "General" else mod + "_" + section
if not re.fullmatch(r"-?\d+(\.\d+)?|true|false", value): value = '"%s"' % value
lines = open(path).read().splitlines() if os.path.exists(path) else []
head = "[%s]" % section
if head not in lines: lines += [head, ""]
at = lines.index(head) + 1
for i in range(at, len(lines)):
    if lines[i].startswith("["): break
    if re.match(re.escape(key) + r"\s*=", lines[i]): del lines[i]; break
lines.insert(at, "%s = %s" % (key, value))
open(path, "w").write("\n".join(lines) + "\n")
EOF
}

# The game process of this rig (not one the user may be playing).
game_pid() {
    local p
    for p in $(pgrep -f '^[A-Z]:.*SIGNALIS\.exe' || true); do
        # (No pipe: with pipefail a grep that is done early makes it fail now and then.)
        if grep -qz "^WINEPREFIX=$RIG/pfx" "/proc/$p/environ" 2>/dev/null; then echo "$p"; return 0; fi
    done
    return 1
}

# build_mods DIR...: builds the mods (and the rig helper) into the rig's Mods folder.
build_mods() {
    local mod
    rm -rf "${MODS:?}"; mkdir -p "$MODS"
    [ $# -gt 0 ] || return 0
    [ -f "$G/MelonLoader/Managed/Assembly-CSharp.dll" ] || die "no generated game assemblies yet: tools/rig.sh run --bare first"
    for mod in "$@"; do
        make -s -C "$ROOT/$mod" install MELON_DIR="$G" > "$OUT/build-$mod.log" 2>&1 || { grep -m15 'error' "$OUT/build-$mod.log"; die "$mod does not build"; }
    done
    dotnet build "$ROOT/tools/rigmod/RigHelper.csproj" -c Release -p:MelonDir="$G" > "$OUT/build-rig.log" 2>&1 || { grep -m15 'error' "$OUT/build-rig.log"; die "the rig helper does not build"; }
    cp "$ROOT/tools/rigmod/bin/Release/RigHelper.dll" "$MODS/"
}

start() {
    local width=1920 height=1080 bare= test= save= label=run seconds=600 window= args= mods= results=
    local -a sets=() env=()
    while [ $# -gt 0 ]; do
        case $1 in
            --mods) mods=$2; shift ;;
            --bare) bare=1 ;;
            --size) width=${2%x*}; height=${2#*x}; shift ;;
            --test) test=$2; shift ;;
            --save) save=$2; shift ;;
            --set) sets+=("$2"); shift ;;
            --env) env+=("$2"); shift ;;
            --window) window=1 ;;
            --args) args=$2; shift ;;
            --label) label=$2; shift ;;
            --seconds) seconds=$2; shift ;;
            *) die "unknown option $1" ;;
        esac
        shift
    done
    [ -f "$RIG/run.pid" ] && die "a run is active; tools/rig.sh stop"
    pgrep -x steam > /dev/null || die "the Steam client is not running"

    setup
    [ -n "$mods" ] || mods=$(all_mods)
    [ -z "$bare" ] || mods=
    # shellcheck disable=SC2086
    build_mods $mods
    local mod name s
    for mod in $(all_mods); do
        name=$(mod_name "$mod")
        rm -rf "$USERDATA/${name,,}test" "$USERDATA/$name.cfg"
    done
    rm -f "$LOG"
    # No console window and no splash screen: there is no desktop to put them on.
    args="--melonloader.hideconsole --melonloader.disablestartscreen $args"
    if [ -n "$test" ]; then
        set_config "${test%%:*}:Test.Mode=${test#*:}"
        results=$(results "${test%%:*}")
    fi
    for s in "${sets[@]}"; do set_config "$s"; done
    prepare_prefix
    prepare_save "${save:-$RIG/snapshot}" "$width" "$height"
    rm -f "$OUT"/display "$RIG/sound-guard.txt"

    {
        echo '#!/usr/bin/env bash'
        # SIGNALIS.exe is wrapped in Steam's DRM: it only starts with the Steam client running and this app id.
        # So the game is started the way Steam starts it (Proton inside the Steam runtime, umu-run cuts the client
        # off). tools/rigmod keeps the runs from earning achievements.
        echo "export WINEPREFIX='$RIG/pfx' STEAM_COMPAT_DATA_PATH='$RIG/pfx' STEAM_COMPAT_CLIENT_INSTALL_PATH='$STEAM'"
        echo "export STEAM_COMPAT_INSTALL_PATH='$G' STEAM_COMPAT_LIBRARY_PATHS='$RIG' STEAM_COMPAT_TOOL_PATHS='$PROTON:$RUNTIME'"
        echo "export SteamAppId=$APPID SteamGameId=$APPID STEAM_COMPAT_APP_ID=$APPID"
        # MelonLoader's version.dll instead of Wine's. No sound driver, so the game has no sound device at all. (A
        # silent sink isn't enough: programs like EasyEffects move every stream to their own sink.)
        echo "export WINEDLLOVERRIDES='version=n,b;winepulse.drv,winealsa.drv,wineoss.drv=d'"
        local pair
        for pair in "${env[@]}"; do echo "export ${pair%%=*}='${pair#*=}'"; done
        echo "echo \"\${DISPLAY:-} \${GAMESCOPE_WAYLAND_DISPLAY:-}\" > '$OUT/display'"
        echo "cd '$G'"
        echo "exec '$RUNTIME/_v2-entry-point' --verb=waitforexitandrun -- '$PROTON/proton' waitforexitandrun '$G/SIGNALIS.exe' -screen-width $width -screen-height $height -screen-fullscreen 0 $args"
    } > "$RIG/launch.sh"
    chmod +x "$RIG/launch.sh"

    printf 'label=%s\nmods=%s\nstarted=%s\nlimit=%s\ntest=%s\nresults=%s\n' "$label" "$(echo $mods)" "$(date +%Y%m%d-%H%M%S)" "$seconds" "$test" "$results" > "$RIG/run.info"
    if [ -n "$window" ]; then
        hyprctl dispatch "hl.dsp.exec_cmd(\"$RIG/launch.sh\", { workspace = \"$WORKSPACE silent\" })" >/dev/null
        echo window > "$RIG/run.pid"
    else
        setsid gamescope --backend headless -W "$width" -H "$height" -w "$width" -h "$height" -r 60 -- \
            "$RIG/launch.sh" > "$OUT/gamescope.log" 2>&1 &
        echo $! > "$RIG/run.pid"
    fi
    guard_sound > /dev/null 2>&1 &
    hands > "$OUT/hands.log" 2>&1 &
    return 0
}

# The test's hands: lines in the results file that start with "@x " are xdotool arguments (key presses, mouse), "@shot
# NAME" takes a screenshot. So a test can use the real keyboard and mouse path of the game.
hands() {
    local line results
    results=$(run_results)
    [ -n "$results" ] || return 0
    while [ -f "$RIG/run.pid" ] && [ ! -f "$results" ]; do sleep 0.5; done
    [ -f "$results" ] || return 0
    tail -n +1 -F --pid="$(game_pid || echo 1)" "$results" 2>/dev/null | while read -r line; do
        line=${line%$'\r'}      # (the mod writes Windows line ends; xdotool would type them)
        case $line in
            "@x "*) eval "DISPLAY='$(display 1)' xdotool ${line#@x }" ;;
            "@shot "*) GAMESCOPE_WAYLAND_DISPLAY=$(display 2) gamescopectl screenshot "$OUT/${line#@shot }.png" >/dev/null ;;
        esac
    done
}

# Stops the run if the game makes sound after all: the tests run while the computer is in use.
guard_sound() {
    local i p
    command -v pactl > /dev/null || return 0
    for i in $(seq 1 90); do
        sleep 2
        [ -f "$RIG/run.pid" ] || return 0
        for p in $(pactl -f json list sink-inputs 2>/dev/null | python3 -I -c '
import json, sys
for s in json.load(sys.stdin):
    p = s.get("properties", {})
    if "SIGNALIS" in p.get("application.name", "").upper(): print(p.get("application.process.id", 0))' 2>/dev/null); do
            if grep -qz "^WINEPREFIX=$RIG/pfx" "/proc/$p/environ" 2>/dev/null; then
                echo "the game has a sound stream, run stopped" > "$RIG/sound-guard.txt"
                stop
                return 1
            fi
        done
    done
}

wait_done() {
    local limit=${1:-600} i seen= results
    results=$(run_results)
    for ((i = 0; i < limit; i += 2)); do
        sleep 2
        [ -f "$RIG/run.pid" ] || { echo "stopped"; return; }
        if game_pid > /dev/null; then seen=1; elif [ -n "$seen" ]; then echo "game exited"; return; elif [ $i -gt 120 ]; then echo "the game did not start"; return; fi
        [ -n "$results" ] && grep -q '^DONE' "$results" 2>/dev/null && { echo "test done"; return; }
    done
    echo "time limit"
}

stop() {
    local pid out label started d
    # Only this prefix's processes.
    WINEPREFIX=$RIG/pfx "$PROTON/files/bin/wineserver" -k 2>/dev/null || true
    pid=$(cat "$RIG/run.pid" 2>/dev/null || true)
    if [ -n "$pid" ] && [ "$pid" != window ]; then
        sleep 2
        kill -- "-$pid" 2>/dev/null || kill "$pid" 2>/dev/null || true
    fi
    rm -f "$RIG/run.pid"
    [ -f "$RIG/run.info" ] || return 0
    label=$(sed -n 's/^label=//p' "$RIG/run.info"); started=$(sed -n 's/^started=//p' "$RIG/run.info")
    out=$RIG/runs/$started-$label
    mkdir -p "$out"
    mv "$OUT"/*.png "$out/" 2>/dev/null || true
    cp "$OUT/gamescope.log" "$LOG" "$RIG/pfx/$DATA/Player.log" "$RIG/run.info" "$USERDATA"/*.cfg "$out/" 2>/dev/null || true
    for d in "$USERDATA"/*test; do [ -d "$d" ] && cp -r "$d" "$out/"; done
    [ -f "$RIG/sound-guard.txt" ] && cat "$RIG/sound-guard.txt"
    rm -f "$RIG/run.info"
    ln -sfn "$out" "$RIG/last"
    echo "$out"
}

display() { cut -d' ' -f"$1" "$OUT/display" 2>/dev/null; }

main() {
    case ${1:-} in
        setup) shift; setup "$@"; prepare_prefix ;;
        start) shift; start "$@" ;;
        wait) wait_done "${2:-}" ;;
        stop) stop ;;
        run)
            shift
            start "$@"
            wait_done "$(sed -n 's/^limit=//p' "$RIG/run.info")"
            stop ;;
        x) shift; DISPLAY=$(display 1) xdotool "$@" ;;
        shot) GAMESCOPE_WAYLAND_DISPLAY=$(display 2) gamescopectl screenshot "$(realpath -m "$2")" >/dev/null ;;
        pid) game_pid ;;
        status) cat "$RIG/run.info" 2>/dev/null || echo "no run"; game_pid || true; tail -n 3 "$LOG" 2>/dev/null || true ;;
        *) sed -n '2,26p' "$0" ;;
    esac
}
main "$@"; exit
