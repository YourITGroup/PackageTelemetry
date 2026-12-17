import { afterEach, describe, expect, it } from 'vitest';
import './package-telemetry-dashboard.element.js';
import type { PackageTelemetryDashboardElement } from './package-telemetry-dashboard.element.js';
import type { PackageTelemetryStatus } from './status.js';

afterEach(() => {
    document.body.innerHTML = '';
});

const willSend: PackageTelemetryStatus = {
    umbracoLevel: 'Basic',
    willSend: true,
    blockReason: null,
    packages: [{ id: 'OpenOrClosed', version: '17.6.0', disabled: false }],
    nextReport: '{\n  "schemaVersion": 1,\n  "packages": []\n}',
    lastSend: null,
};

async function settle(element: PackageTelemetryDashboardElement) {
    for (let round = 0; round < 3; round += 1) {
        await new Promise((resolve) => setTimeout(resolve, 0));
        await element.updateComplete;
    }
}

async function mount(fetchStatus: () => Promise<PackageTelemetryStatus>) {
    const element = document.createElement('package-telemetry-dashboard') as PackageTelemetryDashboardElement;
    element.fetchStatus = fetchStatus;
    document.body.appendChild(element);
    await settle(element);
    const root = element.shadowRoot!;
    return { element, root, text: () => (root.textContent ?? '').replace(/\s+/g, ' ') };
}

describe('package telemetry dashboard', () => {
    it('shows the level, the packages and the exact JSON when it will send', async () => {
        const { root, text } = await mount(async () => willSend);

        expect(text()).toContain('Basic');
        expect(text()).toContain('OpenOrClosed 17.6.0');
        expect(root.querySelector('pre')!.textContent).toBe(willSend.nextReport);
    });

    it('marks a package switched off in appsettings', async () => {
        const { text } = await mount(async () => ({
            ...willSend,
            packages: [...willSend.packages, { id: 'Other', version: '1.0.0', disabled: true }],
        }));

        expect(text()).toContain('Other 1.0.0 (switched off in appsettings)');
    });

    it.each([
        ['DisabledInSettings', 'switched off in appsettings (PackageTelemetry:Disabled)'],
        ['MinimalLevel', "Umbraco's telemetry level is Minimal"],
        ['DevelopmentEnvironment', 'the site runs in the Development environment (set PackageTelemetry:SendInDevelopment to send)'],
        ['InvalidEndpoint', 'PackageTelemetry:Endpoint is not an https address'],
    ])('explains why nothing is sent: %s', async (blockReason, explanation) => {
        const { root, text } = await mount(async () => ({ ...willSend, willSend: false, blockReason, nextReport: null }));

        expect(text()).toContain(explanation);
        expect(root.querySelector('pre')).toBeNull();
    });

    it('says so when it will send but no package is reporting', async () => {
        const { root, text } = await mount(async () => ({ ...willSend, nextReport: null }));

        expect(text()).toContain('no package is reporting');
        expect(root.querySelector('pre')).toBeNull();
    });

    it("links to Umbraco's telemetry settings", async () => {
        const { root } = await mount(async () => willSend);

        expect(root.querySelector('a[href="/umbraco/section/settings/dashboard/telemetry"]')).not.toBeNull();
    });

    it('shows the last send and whether it succeeded', async () => {
        const failed = await mount(async () => ({
            ...willSend,
            lastSend: { attemptedUtc: '2026-12-17T03:00:00+00:00', succeeded: false, outcome: 'HTTP 500' },
        }));
        expect(failed.text()).toContain('HTTP 500');
        expect(failed.text()).toContain('failed');

        document.body.innerHTML = '';
        const never = await mount(async () => willSend);
        expect(never.text()).toContain('Not sent yet');
    });

    it('shows an error when the status cannot be loaded', async () => {
        const { root, text } = await mount(async () => {
            throw new Error('403');
        });

        expect(text()).toContain('could not be loaded');
        expect(root.querySelector('pre')).toBeNull();
    });
});
