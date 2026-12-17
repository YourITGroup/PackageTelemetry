# YourITGroup.PackageTelemetry.Contract

The message format for YourITGroup's Umbraco package telemetry: the daily report a site sends, its
JSON form, and the limits both ends enforce. It has no Umbraco dependency.

You don't reference this package yourself. It comes with
[YourITGroup.PackageTelemetry](https://www.nuget.org/packages/YourITGroup.PackageTelemetry), the
sender that Umbraco packages use. What is sent, when, and how to switch it off are described in the
repository README: https://github.com/YourITGroup/PackageTelemetry#readme
