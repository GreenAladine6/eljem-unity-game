# Generates documentary narration & NPC voice-over WAV files into Assets/Resources/ElJemAudio/Voices/
# using local Windows Speech Synthesis. Run from a standard Windows PowerShell prompt in the project root.
param(
    [string]$CsvPath = "Tools\ElJem_Narration_Script.csv",
    [string]$OutDir = "Assets\Resources\ElJemAudio\Voices"
)

Add-Type -AssemblyName System.Speech
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$rows = Import-Csv $CsvPath
$synth = New-Object System.Speech.Synthesis.SpeechSynthesizer
$synth.Rate = -1

foreach ($row in $rows) {
    $outPath = Join-Path $OutDir ($row.VoiceKey + ".wav")
    $synth.SetOutputToWaveFile($outPath)
    $synth.Speak($row.Text)
    $synth.SetOutputToNull()
    Write-Host "Generated $outPath"
}

$synth.Dispose()
Write-Host "Completed voice generation. Reimport Assets in Unity."
