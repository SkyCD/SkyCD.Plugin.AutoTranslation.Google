[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.AutoTranslation.Google?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.AutoTranslation.Google?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.Google/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.AutoTranslation.Google/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.Google/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.AutoTranslation.Google/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.Google/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Google Translate

Automatic translation turns catalog text into another language. This plugin adds
[Google Translate](https://translate.google.com) as a provider for that feature. It offers two
methods: [Google Cloud Translation](https://cloud.google.com/translate), the official service,
which needs an API key (a credential that identifies your Google Cloud account), and an
unofficial Google Translate endpoint that needs no key. Set the plugin up under
**Options → Auto Translators**, then choose the configured method in the plugin that uses
translation.

![The Google Translate page under Options → Auto Translators](.github/images/SkyCD.Plugin.AutoTranslation.Google-options.png)

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "Google Translate" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.AutoTranslation.Google.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.Google/releases).
2. Extract it and copy the plugin assembly from `lib/net10.0/` into a new folder under your
   SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Configuration

Open **Options → Auto Translators** and select **Google Translate**.

### Method

Choose the translation service:

- **Google Cloud Translation**: create a Google Cloud project, enable the Cloud Translation
  service and a billing account, then create an API key in the Google Cloud console and paste
  it into the **API key** field. The page links to the
  [credentials console](https://console.cloud.google.com/apis/credentials). Google applies a
  free monthly translation allowance; usage beyond it is billed. Requests carry up to 25 values
  and stay under 100,000 bytes; a single value larger than that is rejected.
- **Google Translate (unofficial, no key)**: needs no setup. It translates one value per
  request, and values are limited to 4,000 characters. Google does not support this endpoint
  publicly; it has no guaranteed availability, stability, or published quota and may change or
  be blocked at any time.

Every request must complete within 20 seconds.

### Test

**Test** sends a short sample translation request, which may use your provider quota or incur
charges. The result dialog reports success, a missing key, a rejected request, a quota or rate
limit, a network problem, or a timeout.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.Google/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK; check out [SkyCD](https://github.com/SkyCD/SkyCD) at
  `main` under `.host/SkyCD` (or point the MSBuild property `SkyCDHostRoot` at that checkout);
  restore requires access to the SkyCD GitHub Packages feed.
- Build and test: `dotnet build SkyCD.Plugin.AutoTranslation.Google.slnx -c Release` and
  `dotnet test SkyCD.Plugin.AutoTranslation.Google.slnx -c Release --no-build`.
- The tests run against stub HTTP handlers, so they never call Google services.

The plugin is licensed under the BSD 2-Clause license; see [LICENSE](LICENSE).