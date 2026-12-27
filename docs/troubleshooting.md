# Troubleshooting

`docker compose logs cretproduct` shows the log. It holds no keys.

## The provider

| Message | What to do |
| --- | --- |
| The provider refused the key. | Enter the key again under **Providers**. For another service than OpenAI, check the address too |
| The key may not use this model or address. | Take a model that your key allows |
| The credit of this key is used up. | Add credit with your provider |
| The provider is busy: too many requests. | Wait and look up again |
| The provider does not know this model or address. | Check the name of the model. The address ends before `/responses` |
| The provider answered without searching the web. | The model or the address has no web search. Take another one |
| The provider did not answer within 240 seconds. | Look up again, choose a lower effort, or raise [`Providers__TimeoutSeconds`](configuration.md) |
| Codex is not signed in, or its login has expired. | Press **Sign in** under **Providers** |
| The usage limit of the subscription is reached. | Wait until your limit is renewed, or choose another provider |
| The code was not confirmed in time. | Press **Sign in** again; a code is valid for fifteen minutes. If ChatGPT refuses it, allow signing in with a code for Codex in its security settings |

## The answers

| What you see | Why, and what to do |
| --- | --- |
| Uncertain: Code not seen on a page | The pages that show the code refuse a visit by a program, or none shows it. Open the sources and judge for yourself |
| Uncertain: Mostly one source | Few sites know this product, or one knows more than the others. Look up again, with the type number instead of the barcode |
| Uncertain: Fits several versions | Choose the version under *Which one is it?* |
| Not found, for a product that exists | Try the type number or the name. The barcode of a country version is often on few pages |
| A picture is missing or wrong | Press **Another picture** and paste the address of one |
| The check digit of this barcode is wrong | A digit was mistyped or misread |

## The service

| What you see | Why, and what to do |
| --- | --- |
| "Bad Request - Invalid Hostname" | You opened it under a name that is not in [`AllowedHosts`](configuration.md) |
| The maximum of lookups in 24 hours is reached | Wait, or raise [`Lookups__MaximumPerDay`](configuration.md) |
| "The service stopped during this lookup" | It restarted while the lookup ran. Start the lookup again |
| The container stops at once | The log names the setting that is wrong, or a volume that the user `1654` cannot write |
