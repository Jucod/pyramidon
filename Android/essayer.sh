#!/usr/bin/env bash
# Installe l'APK sur un téléphone virtuel et vérifie que le jeu se charge jusqu'au bout.
# On s'arrête là : sans vraie carte graphique, le téléphone virtuel plante dès la première image en 3D.
#   essayer.sh <fichier.apk> <dossier du journal>
set -euo pipefail
apk=$1 sortie=$2 nom=com.jucod.pyramidon
mkdir -p "$sortie"
export ANDROID_AVD_HOME="$HOME/.android/avd"; mkdir -p "$ANDROID_AVD_HOME"
export PATH="$ANDROID_HOME/emulator:$ANDROID_HOME/platform-tools:$ANDROID_HOME/cmdline-tools/latest/bin:$PATH"

echo 'KERNEL=="kvm", GROUP="kvm", MODE="0666", OPTIONS+="static_node=kvm"' | sudo tee /etc/udev/rules.d/99-kvm.rules >/dev/null
sudo udevadm control --reload-rules && sudo udevadm trigger --name-match=kvm

image="system-images;android-34;google_apis;x86_64"
sdkmanager emulator "$image" </dev/null | grep -v '%' || true
echo no | avdmanager create avd -n essai -k "$image" -d pixel_6 >/dev/null
reglages="$ANDROID_AVD_HOME/essai.avd/config.ini"
sed -i '/^hw.lcd\|^skin/d' "$reglages"
printf 'hw.lcd.width=360\nhw.lcd.height=800\nhw.lcd.density=160\n' >> "$reglages"
emulator -avd essai -no-window -no-audio -no-boot-anim -no-snapshot -no-metrics -gpu lavapipe -memory 6144 -cores 4 > "$sortie/telephone.txt" 2>&1 &
emulateur=$!
sleep 5; kill -0 $emulateur || { cat "$sortie/telephone.txt"; exit 1; }

timeout 120 adb wait-for-device
timeout 180 adb shell 'while [ "$(getprop sys.boot_completed)" != 1 ]; do sleep 2; done'
timeout 60 adb install "$apk"
timeout 10 adb logcat -c
adb logcat -v time Pyramidon:V AndroidRuntime:E '*:S' > "$sortie/journal.txt" 2>/dev/null &
timeout 60 adb shell am start -W -n $nom/.Jeu | grep -E "Status|TotalTime"

pret=non
for i in $(seq 1 90); do
    grep -q "Pyramidon est pret" "$sortie/journal.txt" && { pret=oui; break; }
    kill -0 $emulateur 2>/dev/null || break
    sleep 1
done
echo "--- messages du jeu"; grep -v "memorysetup\|getFrequency\|decompressing" "$sortie/journal.txt" | cut -c1-240 | tail -40 || true
echo "images à déballer au démarrage : $(grep -c decompressing "$sortie/journal.txt" || true)"
echo "le jeu s'est chargé jusqu'au bout : $pret"
kill -9 $emulateur 2>/dev/null || true
if grep -E "^.{18,20} ?E/(Pyramidon|AndroidRuntime)" "$sortie/journal.txt"; then exit 1; fi
[ $pret = oui ]
