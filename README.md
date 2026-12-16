# YourITGroup.PackageTelemetry

Anonymous daily usage counts for YourITGroup's Umbraco packages.

We publish Umbraco packages, such as [OpenOrClosed](https://github.com/umbraco-community/OpenOrClosed),
and want to know which of their features people use, so we can decide where to put our effort. Each
of our packages references this one. Once a day it sends one small report listing the installed
packages and which of their features are in use. The report follows the level set in Umbraco's own
**Settings › Telemetry data**, you can switch it off in appsettings, and the **Settings › Package
telemetry** dashboard shows the exact JSON before it is sent.

This repository holds two packages:

- **YourITGroup.PackageTelemetry:** the sender, with the dashboard. Umbraco 17 and 18 (`net10.0`)
  and Umbraco 19 (`net11.0`).
- **YourITGroup.PackageTelemetry.Contract:** the report's format, shared with the receiver.

## What is sent

One report per site per day covers every package that uses this sender:

```json
{
  "schemaVersion": 1,
  "siteId": "0403e47e-efe7-4cf2-8e97-148681dafc10",
  "umbracoVersion": "17.9.0",
  "dotnetVersion": "10.0.1",
  "telemetryLevel": "Detailed",
  "packages": [
    {
      "id": "OpenOrClosed",
      "version": "17.6.0",
      "features": {
        "editors.holidays": 2,
        "holidays.source": "Rules",
        "holidays.ruleKinds": ["easter", "weekday"],
        "holidays.regionReferences": true,
        "holidays.countries": ["AU", "CN"]
      }
    }
  ]
}
```

| Field | What it is |
|---|---|
| `schemaVersion` | The version of this format, `1`. |
| `siteId` | Umbraco's own anonymous site identifier, the same one Umbraco's telemetry sends. |
| `umbracoVersion` | The Umbraco version the site runs. |
| `dotnetVersion` | The .NET runtime version. |
| `telemetryLevel` | The level set in Settings › Telemetry data: `Basic` or `Detailed`. |
| `packages[].id`, `packages[].version` | Each package and its version. |
| `packages[].features` | Counts and settings choices each package reports. Each package's README lists its own. |

**Never sent:** content, names, URLs, domains, email addresses, IP addresses or machine names. The
receiver doesn't store IP addresses either.

The report is plain JSON, POSTed over HTTPS with a 10-second timeout.

## When it is sent

It follows the level chosen in Umbraco's **Settings › Telemetry data**:

| Umbraco's level | What is sent |
|---|---|
| **Minimal** | Nothing, not even the site id. |
| **Basic** | The report above, with each package's features marked Basic. |
| **Detailed** | Everything above, plus the features marked Detailed. Umbraco uses this level when the site has never chosen one. |

- A background job sends the report once a day. The first send comes a random 5 to 60 minutes after
  the site starts.
- A load-balanced site sends once: only the single server or the scheduling publisher sends.
- Restarts don't cause extra sends. The time of the last attempt is kept in Umbraco's database, and
  nothing more is sent until 23 hours have passed, whether or not that attempt succeeded.
- If the receiver is down, the site loses nothing but that day's report. Failures are logged at
  Debug level and never reach the site.
- At startup, one Information line in the log says which packages will report and at which level, or
  why nothing will be sent.

## Switching it off

In `appsettings.json`:

```json
{
  "PackageTelemetry": {
    "Disabled": true
  }
}
```

| Setting | Default | Effect |
|---|---|---|
| `PackageTelemetry:Disabled` | `false` | `true` switches package telemetry off for every package. |
| `PackageTelemetry:Packages:<id>:Disabled` | `false` | `true` leaves one package out, for example `PackageTelemetry:Packages:OpenOrClosed:Disabled`. |
| `PackageTelemetry:SendInDevelopment` | `false` | Nothing is sent from a site running in the `Development` environment unless this is `true`, so developers' machines don't count. |
| `PackageTelemetry:Endpoint` | our receiver | Where reports go. It must be an `https` address. |

Setting Umbraco's telemetry level to **Minimal** also stops it.

## Seeing what is sent

**Settings › Package telemetry** in the backoffice shows:

- Umbraco's telemetry level, with a link to change it;
- whether reports are sent, and if not, why not;
- the packages that will report;
- the exact JSON of the next report;
- when the last report was sent, and whether it succeeded.

## Retention

Reports are kept for 13 months, then deleted.

## Results

The totals will be published on a public results page, coming with the receiver.

## For package authors

A package reports its features through a provider:

```csharp
using Umbraco.Cms.Core.Services;
using YourITGroup.PackageTelemetry;
using YourITGroup.PackageTelemetry.Contract;

public sealed class MyPackageTelemetryProvider(IDataTypeService dataTypes) : IPackageTelemetryProvider
{
    public string PackageId => "MyPackage";

    public string PackageVersion =>
        typeof(MyPackageTelemetryProvider).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public async Task<IReadOnlyList<TelemetryFeature>> GetFeaturesAsync(CancellationToken cancellationToken)
    {
        var editors = (await dataTypes.GetByEditorAliasAsync("MyPackage.Editor")).ToList();

        return
        [
            new("editors.count", editors.Count, TelemetryLevel.Basic),
            new("editors.multiple", editors.Any(e => e.ConfigurationData.ContainsKey("multiple")), TelemetryLevel.Basic),
            new("editors.modes", editors.Select(e => e.EditorUiAlias ?? "default").Distinct().Take(100).ToArray(), TelemetryLevel.Detailed),
        ];
    }
}
```

Register it in the package's composer. The first package to call `AddPackageTelemetry` also sets up
the shared job and dashboard, so several packages on one site still send one report:

```csharp
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

public sealed class MyPackageComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder) => builder.AddPackageTelemetry<MyPackageTelemetryProvider>();
}
```

`TelemetryLevel` here is the contract's own (`YourITGroup.PackageTelemetry.Contract`), not Umbraco's.
A feature is sent when the site's level is at or above the feature's level.

**The rules for features:**

- **Nothing personal or identifying, in keys or values:** no content, names, URLs, domains, email
  addresses, IP addresses or machine names. Report counts, on/off choices, and values from a fixed
  set your package defines (such as `Rules` or `Dates`). The sender can check a value's shape, not
  its meaning, so this rule is yours to keep.
- **Feature values** are one of: `true`/`false`, a whole number from 0 to 1,000,000, a string of up to
  100 characters, or a list of up to 100 such strings. Nothing nested.
- **Feature keys** are lower-case dotted names, up to 64 characters, matching
  `^[a-z][a-z0-9]*(\.[a-zA-Z0-9]+)*$`; at most 50 per package.
- The whole body is at most 32 KB. The sender drops a package's invalid features (and logs it), never
  the whole report.
- A key keeps its meaning and its type for good: a package that needs a different type adds a new key.
- `GetFeaturesAsync` must be cheap: no content scans. Read data types, settings, and state the package
  already keeps.

Providers are singletons, so they must not take scoped services. If a provider throws, even in
its constructor, that package is left out for the day and the others still send. An invalid
feature is dropped with a Warning in the log naming the package and the key. If two providers use
the same package id, the first registered wins. If the report would exceed 32 KB, the features of
the package with the most data are dropped until it fits; its version is still reported.

List your package's keys in its own README, with a link here.

## For testing

To watch reports arrive at a receiver on your own machine:

| Setting | Effect |
|---|---|
| `PackageTelemetry:Endpoint` | Plain `http` is allowed only to the local machine, for example `http://localhost:5099/report`. |
| `PackageTelemetry:FirstRunDelay` | Replaces the random 5 to 60 minute wait before the first send, for example `00:00:30`. |
| `PackageTelemetry:SendInDevelopment` | `true`, to send from a Development site. |

The 23-hour rule still applies. To send again sooner, delete the `PackageTelemetry.LastSend` row
from the `umbracoKeyValue` table.

If nothing arrives, check that Umbraco knows the site's address, for example through
`Umbraco:CMS:WebRouting:UmbracoApplicationUrl`. Until it does, the server never registers its role,
and Umbraco runs none of its once-per-site jobs: neither this one nor its own telemetry.

## Preview note

In the `1.0.0-preview` releases the default endpoint is a placeholder that never resolves, so nothing
leaves the site unless you set `PackageTelemetry:Endpoint` yourself. It becomes our receiver's
address once the receiver is live.

## License

MIT.
