# Troubleshooting

| Problem | Try this |
|---|---|
| Windows says it protected your PC | The app is not code-signed. Check the SHA-256 on the release page. If you are happy to run it, choose **More info**, then **Run anyway**. |
| Smart App Control blocks it | There is no per-app exception, and we do not suggest turning this protection off. [Build it yourself](../CONTRIBUTING.md#build-it) on a PC without it, or wait for a signed release. |
| "Claude did not accept the API key" | Paste the key again in **Settings**. It must be an API key from the Claude Console. A Claude subscription is separate and does not include one. |
| Claude returned an error about credit | Add credit in the Claude Console. |
| "Gemini would not connect" | Check the Gemini key and the voice model name in **Settings**. |
| No sound from the microphone | In Windows, open **Settings > Privacy & security > Microphone** and let desktop apps use it. Check that the right microphone is the default. |
| It answers itself | Use headphones, or turn the speakers down. |
| It clicks the wrong place | Say what the button is called. Some apps, such as games, do not share their buttons with Windows, so it has to work from a picture. |
| It cannot control one app | That app may be running as administrator. Open it normally instead. |
| A panel does not open | Panels need Microsoft Edge or Chrome. |
| Live watching misses things | It checks a few pictures at a time. Slow things down, improve the light if you use a camera, or choose a stronger watching model. |
| It keeps going | Press **Esc**. If that fails, close it from Task Manager. |

## Still stuck?

[Open an issue](../../../issues/new/choose). Say what you asked for, what happened, and your Windows version. **Never include an API key**, and check pictures for private details first.
