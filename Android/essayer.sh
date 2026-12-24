#!/usr/bin/env bash
# Installe l'APK sur un téléphone virtuel, joue un peu, et prend des photos.
#   essayer.sh <fichier.apk> <dossier des photos> [affichage] [version d'Android] [options du téléphone]
set -euo pipefail
apk=$1 photos=$2 affichage=${3:-lavapipe} version=${4:-34} options=${5:-} nom=com.jucod.pyramidon
mkdir -p "$photos"
export ANDROID_AVD_HOME="$HOME/.android/avd"; mkdir -p "$ANDROID_AVD_HOME"
export PATH="$ANDROID_HOME/emulator:$ANDROID_HOME/platform-tools:$ANDROID_HOME/cmdline-tools/latest/bin:$PATH"

echo 'KERNEL=="kvm", GROUP="kvm", MODE="0666", OPTIONS+="static_node=kvm"' | sudo tee /etc/udev/rules.d/99-kvm.rules >/dev/null
sudo udevadm control --reload-rules && sudo udevadm trigger --name-match=kvm

image="system-images;android-$version;google_apis;x86_64"
sdkmanager emulator "$image" </dev/null | grep -v '%' || true
echo no | avdmanager create avd -n essai -k "$image" -d pixel_6 >/dev/null
reglages="$ANDROID_AVD_HOME/essai.avd/config.ini"
sed -i '/^hw.lcd\|^hw.keyboard\|^skin/d' "$reglages"
printf 'hw.lcd.width=360\nhw.lcd.height=800\nhw.lcd.density=160\nhw.keyboard=yes\n' >> "$reglages"
emulator -avd essai -no-window -no-boot-anim -no-snapshot -no-metrics $options -gpu "$affichage" -memory 6144 -cores 4 > "$photos/telephone.txt" 2>&1 &

emulateur=$!
sleep 5; kill -0 $emulateur || { cat "$photos/telephone.txt"; exit 1; }

timeout 120 adb wait-for-device
timeout 300 adb shell 'while [ "$(getprop sys.boot_completed)" != 1 ]; do sleep 2; done'
adb shell settings put global window_animation_scale 0
adb shell dumpsys package com.google.android.webview | grep -m1 versionName || true
if [ "$apk" = aucun ]; then       # pour savoir si le téléphone virtuel tient debout tout seul
    for i in 1 2 3 4 5 6 7 8 9 10; do sleep 12; "$ANDROID_HOME/platform-tools/adb" shell uptime; done
    kill -0 $emulateur && echo "le téléphone virtuel a tenu"; exit
fi
adb install "$apk"

# si le téléphone virtuel se bloque, on s'arrête au lieu d'attendre
adb() { timeout 60 "$ANDROID_HOME/platform-tools/adb" "$@"; }
( while sleep 5; do command adb logcat -d -v time > "$photos/j.tmp" 2>/dev/null && mv "$photos/j.tmp" "$photos/journal_en_cours.txt" || true; done ) &
suivi=$!; trap 'kill $suivi 2>/dev/null || true' EXIT
adb logcat -c

n=0
photo()  { n=$((n + 1)); adb exec-out screencap -p > "$photos/$(printf %02d $n)_$1.png"; }
appuie() { adb shell input tap "$1" "$2"; sleep "${3:-3}"; }
vivant() { adb shell pidof $nom >/dev/null || { echo "le jeu s'est arrêté"; adb logcat -d > "$photos/journal.txt"; exit 1; }; }
lance()  {
    adb logcat -c; adb shell am start -W -n $nom/.Jeu | grep -E "Status|TotalTime"
    timeout 240 "$ANDROID_HOME/platform-tools/adb" shell 'while ! logcat -d -s Pyramidon:V | grep -q "est pret"; do sleep 2; done' || { photo bloque; adb logcat -d > "$photos/journal.txt"; exit 1; }
    sleep 12; vivant
}
son() { adb shell dumpsys audio | grep -A40 "players:" | grep -i "state:" | grep -o "u/pid:[0-9/]*\|state:[a-z]*" | tr '\n' ' '; echo; }

lance; photo titre
adb shell wm size; adb shell dumpsys window | grep -m1 mCurrentRotation || true
echo "son pendant le jeu : $(son)"
appuie 400 264 10; photo qui_es_tu
appuie 560 200 8;  photo choisi
for i in 1 2 3; do appuie 400 90 3; done; photo bulles
for i in 1 2 3 4 5 6 7 8; do appuie 400 90 2; done; photo village
adb shell input swipe 120 260 190 260 2500; photo marche
vivant
adb shell input keyevent HOME; sleep 5; echo "son une fois sorti : $(son)"
adb shell am start -n $nom/.Jeu >/dev/null; sleep 8; photo retour; vivant; echo "son au retour : $(son)"
adb shell input keyevent BACK; sleep 1; photo touche_retour; vivant
adb shell am force-stop $nom; sleep 2
lance; appuie 400 264 10; photo partie_gardee
adb logcat -d > "$photos/journal.txt"
echo "--- messages du jeu"; adb logcat -d -s Pyramidon:V | tail -40
if adb logcat -d -s Pyramidon:E AndroidRuntime:E | grep -E " E (Pyramidon|AndroidRuntime)"; then echo "erreur pendant l'essai"; exit 1; fi
adb emu kill || true
