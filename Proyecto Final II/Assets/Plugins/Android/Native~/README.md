# Whisper local para Android

La demo usa `whisper.cpp` v1.9.6, con inferencia CPU y el modelo multilingüe `tiny-q5_1`.
El modelo se empaqueta en `StreamingAssets/Whisper` y se copia a `Application.persistentDataPath`
antes de cargarlo; después no necesita conexión a Internet.

Para reconstruir el plugin nativo en Windows, ejecuta desde PowerShell:

```powershell
cd "Assets\Plugins\Android\Native~"
.\build-android.ps1 -AndroidPlayerPath "C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Data\PlaybackEngines\AndroidPlayer"
```

Mantén pulsado Espacio en el Editor o la pantalla en Android para grabar; también
se pueden enlazar `StartRecording` y `StopRecording` a controles de UI.

El script compila para `arm64-v8a` y `armeabi-v7a`, las dos arquitecturas habilitadas
en la configuración Android actual. CMake descarga la revisión fijada `v1.9.6` de
`ggml-org/whisper.cpp`; el código fuente descargado se guarda en la carpeta temporal del sistema.
También copia `libc++_shared.so`, runtime requerido por el plugin nativo.

El modelo y `whisper.cpp` se distribuyen bajo MIT. Sus avisos están en
`THIRD_PARTY_NOTICES.md`. La demo sigue aislada de Slenderman: añade
`WhisperStopCommandModule` y `WhisperStopCommandDemo` a un objeto para probarla.
