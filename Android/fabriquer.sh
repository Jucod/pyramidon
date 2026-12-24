#!/usr/bin/env bash
# Fabrique l'application Android avec les outils d'Android, sans Unity.
#   fabriquer.sh <dossier de la version téléphone> <fichier.apk> <numéro de version>
set -euo pipefail
ici=$(cd "$(dirname "$0")" && pwd)
jeu=$1 apk=$2 numero=$3
outils="$ANDROID_HOME/build-tools/36.0.0"
android="$ANDROID_HOME/platforms/android-36/android.jar"
t=$(mktemp -d)

# le jeu : les fichiers sont rangés décompressés, c'est l'APK qui les compresse
mkdir -p "$t/assets/jeu" "$t/classes" "$t/dex"
cp -r "$jeu"/. "$t/assets/jeu/"
find "$t/assets/jeu" -name '*.gz' -exec gunzip {} +
test -s "$t/assets/jeu/index.html"

"$outils/aapt2" compile --dir "$ici/res" -o "$t/res.zip"
"$outils/aapt2" link -I "$android" --manifest "$ici/AndroidManifest.xml" -A "$t/assets" -o "$t/base.apk" \
    --min-sdk-version 26 --target-sdk-version 34 --version-code "$numero" --version-name "1.$numero" "$t/res.zip"

javac --release 11 -encoding UTF-8 -Xlint:-options -classpath "$android" -d "$t/classes" $(find "$ici/java" -name '*.java')
"$outils/d8" --release --min-api 26 --lib "$android" --output "$t/dex" $(find "$t/classes" -name '*.class')
(cd "$t/dex" && zip -q "$t/base.apk" classes.dex)
"$outils/zipalign" -f 4 "$t/base.apk" "$t/aligne.apk"

# signature d'essai, refaite à chaque fabrication : Android n'accepte pas une application sans signature
keytool -genkeypair -keystore "$t/essai.jks" -storepass android -keypass android -alias essai \
    -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=Pyramidon essai" 2>/dev/null
"$outils/apksigner" sign --ks "$t/essai.jks" --ks-pass pass:android --out "$apk" "$t/aligne.apk"
"$outils/apksigner" verify --verbose "$apk" | head -4
"$outils/aapt2" dump badging "$apk" | grep -E "^package|^application-label:|permission|targetSdk" || true
ls -l "$apk"
rm -rf "$t"
