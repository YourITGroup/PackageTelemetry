// Loaded from umbraco-package.json. English only in v1.
export const manifests: Array<UmbExtensionManifest> = [
    {
        type: 'dashboard',
        alias: 'YourITGroup.PackageTelemetry.Dashboard',
        name: 'Package telemetry dashboard',
        element: () => import('./package-telemetry-dashboard.element.js'),
        weight: -100,
        meta: {
            label: 'Package telemetry',
            pathname: 'package-telemetry',
        },
        conditions: [
            {
                alias: 'Umb.Condition.SectionAlias',
                match: 'Umb.Section.Settings',
            },
        ],
    },
];
