#!/bin/bash
# Usage: snapshot.sh out.png [level-index] [--break] [--win] [--cat Take:seconds] — renders the Game scene camera (portrait
# 1170x2532) with that level's props placed; --break stages a mug mid-shatter with effects; --win freezes the win confetti mid-air; --cat poses the cat from
# one of its takes (Sit, StandUp, Guard, Cheer, Celebrate, Dance, Annoyed, Idle, Doze, SitDown); --skin Cat_Calico|Cat_Happy shows that cat; --eyes-shut shows it mid-blink; --hat-test puts a HAT_WIDTH cube on its HatSpot; --hat <id> puts that Closet hat (PartyHat, ChefHat, Beret, StrawHat, WizardHat, Crown) on it; --screen home|pause|pause-gdpr|rooms|levels|closet|closet-hats|closet-confirm|lose|win|coach|coach-flight shows that UI screen; --room N shows the
# level inside room N's backdrop (a room with no levels yet); --theme Assets/…/X.asset shows it in that RoomTheme; --size WxH renders
# at another device's pixels; --set <id> shows that bonus set's level (the level argument and --sheet numbers then count
# from 1 inside the set) (iPad 1536x2048, iPhone SE 750x1334); --sheet 125,126,127 puts those levels (indices)
# side by side in one image, four across. Editor CLOSED (headless).
cd "$(dirname "$0")/../.."
[ -n "$1" ] || { echo "usage: $0 out.png [level] [--break] [--cat Take:seconds] [--screen home|pause]" >&2; exit 2; }
out=$(cd "$(dirname "$1")" && pwd)/$(basename "$1")
args=(-executeMethod Game.Editor.Snapshot.FromCommandLine -snapshotOut "$out" -snapshotLevel "${2:-0}")
shift; shift
while [ $# -gt 0 ]; do
  case "$1" in
    --break) args+=(-snapshotBreak) ;;
    --win) args+=(-snapshotWin) ;;
    --cat) args+=(-snapshotCatPose "$2"); shift ;;
    --skin) args+=(-snapshotSkin "$2"); shift ;;
    --eyes-shut) args+=(-snapshotEyesShut) ;;
    --hat-test) args+=(-snapshotHatTest) ;;
    --hat) args+=(-snapshotHat "$2"); shift ;;
    --screen) args+=(-snapshotScreen "$2"); shift ;;
    --room) args+=(-snapshotRoom "$2"); shift ;;
    --theme) args+=(-snapshotTheme "$2"); shift ;;
    --size) args+=(-snapshotSize "$2"); shift ;;
    --sheet) args+=(-snapshotSheet "$2"); shift ;;
    --set) args+=(-snapshotSet "$2"); shift ;;
  esac
  shift
done
unity run "$PWD" --no-tail -l Logs/snapshot.log -- "${args[@]}" >/dev/null 2>&1
grep -E "\[Snapshot\]|Exception" Logs/snapshot.log | head -5
