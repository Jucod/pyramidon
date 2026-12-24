# Fabrique les voix du jeu avec les voix francaises de Windows (Julie et Paul).
# Tout se passe sur ce PC, sans internet.
# Lancer :  powershell -ExecutionPolicy Bypass -File voix.ps1
param([switch]$Tout, [string[]]$Refaire = @())      # -Refaire d_arc_1,gain_arc : seulement ces phrases

$ici = Split-Path -Parent $MyInvocation.MyCommand.Path
$sortie = Join-Path $ici "..\Assets\_Pyramidon\Resources\Voix"
New-Item -ItemType Directory -Force $sortie | Out-Null

Add-Type -AssemblyName System.Runtime.WindowsRuntime
[void][Windows.Media.SpeechSynthesis.SpeechSynthesizer, Windows.Media.SpeechSynthesis, ContentType = WindowsRuntime]
[void][Windows.Storage.Streams.DataReader, Windows.Storage.Streams, ContentType = WindowsRuntime]

$asTask = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
        $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
function Wait-Operation($op, [Type]$type) {
    $t = $asTask.MakeGenericMethod($type).Invoke($null, @($op))
    $t.Wait(-1) | Out-Null
    $t.Result
}

# qui parle : voix, vitesse, hauteur
$roles = @{
    bastet = @('Microsoft Julie', '-12%', '+14%')
    khepri = @('Microsoft Paul', '-10%', '+18%')
    anubis = @('Microsoft Paul', '-14%', '-22%')
    thot   = @('Microsoft Paul', '-14%', '+2%')
    horus  = @('Microsoft Paul', '-8%', '-10%')
    ra     = @('Microsoft Paul', '-18%', '-30%')
    arthur = @('Microsoft Paul', '-10%', '-4%')
    olaf   = @('Microsoft Paul', '-12%', '-26%')
    merlin = @('Microsoft Paul', '-16%', '+8%')
    robin  = @('Microsoft Paul', '-6%', '+20%')
    dragon = @('Microsoft Paul', '-20%', '-34%')
    scorpion = @('Microsoft Paul', '-4%', '+30%')
    grosos = @('Microsoft Paul', '-16%', '-30%')
    momie  = @('Microsoft Julie', '-20%', '-16%')
}

$synth = New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer
$voixDispo = [Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices
$lignes = Get-Content (Join-Path $ici "_genere\voix.json") -Raw -Encoding UTF8 | ConvertFrom-Json
$fait = 0
foreach ($l in $lignes) {
    $fichier = Join-Path $sortie "$($l.cle).wav"
    if (-not $Tout -and $Refaire -notcontains $l.cle -and (Test-Path $fichier)) { continue }
    $r = $roles[$l.qui]
    $synth.Voice = $voixDispo | Where-Object { $_.DisplayName -eq $r[0] } | Select-Object -First 1
    $texte = [System.Security.SecurityElement]::Escape($l.texte)
    $ssml = "<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='fr-FR'><prosody rate='$($r[1])' pitch='$($r[2])'>$texte</prosody></speak>"
    $flux = Wait-Operation ($synth.SynthesizeSsmlToStreamAsync($ssml)) ([Windows.Media.SpeechSynthesis.SpeechSynthesisStream])
    $lecteur = New-Object Windows.Storage.Streams.DataReader($flux.GetInputStreamAt(0))
    [void](Wait-Operation ($lecteur.LoadAsync([uint32]$flux.Size)) ([uint32]))
    $octets = New-Object byte[] ([int]$flux.Size)
    $lecteur.ReadBytes($octets)
    [System.IO.File]::WriteAllBytes($fichier, $octets)
    $fait++
}
"$fait voix fabriquees, $((Get-ChildItem $sortie -Filter *.wav).Count) au total"
