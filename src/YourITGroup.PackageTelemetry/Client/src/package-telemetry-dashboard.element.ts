import { css, customElement, html, nothing, property, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { fetchPackageTelemetryStatus, type PackageTelemetryStatus } from './status.js';

/** Umbraco's own Settings › Telemetry data screen, where the site's level is chosen. */
export const UMBRACO_TELEMETRY_HREF = '/umbraco/section/settings/dashboard/telemetry';

const REASONS: Record<string, string> = {
    DisabledInSettings: 'switched off in appsettings (PackageTelemetry:Disabled)',
    MinimalLevel: "Umbraco's telemetry level is Minimal",
    DevelopmentEnvironment:
        'the site runs in the Development environment (set PackageTelemetry:SendInDevelopment to send)',
    InvalidEndpoint: 'PackageTelemetry:Endpoint is not an https address',
};

/** Settings › Package telemetry: read-only, it shows exactly what will be sent and why. */
@customElement('package-telemetry-dashboard')
export class PackageTelemetryDashboardElement extends UmbLitElement {
    /** Where the status comes from; tests replace it. */
    @property({ attribute: false })
    fetchStatus: () => Promise<PackageTelemetryStatus> = () => fetchPackageTelemetryStatus(this);

    @state()
    private _status?: PackageTelemetryStatus;

    @state()
    private _failed = false;

    override connectedCallback(): void {
        super.connectedCallback();
        void this.#load();
    }

    async #load() {
        try {
            this._status = await this.fetchStatus();
            this._failed = false;
        } catch {
            this._failed = true;
        }
    }

    override render() {
        if (this._failed) {
            return html`<uui-box headline="Package telemetry">
                <p class="error">The package telemetry status could not be loaded.</p>
            </uui-box>`;
        }

        const status = this._status;
        if (!status) {
            return html`<uui-box headline="Package telemetry"><uui-loader></uui-loader></uui-box>`;
        }

        return html`
            <uui-box headline="Package telemetry">
                <p>
                    Once a day this site sends anonymous usage counts for the packages below. It follows
                    Umbraco's telemetry level, which is <strong>${status.umbracoLevel}</strong>.
                    <a href=${UMBRACO_TELEMETRY_HREF}>Change it in Telemetry data</a>.
                </p>
                ${this.#renderSending(status)}
            </uui-box>

            <uui-box headline="Packages">
                ${status.packages.length === 0
                    ? html`<p>No package has registered.</p>`
                    : html`<ul>
                          ${status.packages.map(
                              (p) =>
                                  html`<li>
                                      ${p.id} ${p.version}${p.disabled ? ' (switched off in appsettings)' : nothing}
                                  </li>`,
                          )}
                      </ul>`}
            </uui-box>

            ${status.nextReport
                ? html`<uui-box headline="The next report">
                      <p>Exactly what will be sent, apart from whitespace:</p>
                      <pre>${status.nextReport}</pre>
                  </uui-box>`
                : nothing}

            <uui-box headline="Last sent">${this.#renderLastSend(status)}</uui-box>
        `;
    }

    #renderSending(status: PackageTelemetryStatus) {
        if (!status.willSend) {
            const reason = (status.blockReason && REASONS[status.blockReason]) ?? status.blockReason ?? 'unknown';
            return html`<p><strong>Nothing is sent:</strong> ${reason}.</p>`;
        }

        return status.nextReport
            ? html`<p>Reports are sent.</p>`
            : html`<p><strong>Nothing is sent:</strong> no package is reporting.</p>`;
    }

    #renderLastSend(status: PackageTelemetryStatus) {
        const last = status.lastSend;
        if (!last) {
            return html`<p>Not sent yet.</p>`;
        }

        const when = new Date(last.attemptedUtc).toLocaleString();
        return html`<p>${when}: ${last.succeeded ? 'succeeded' : 'failed'} (${last.outcome}).</p>`;
    }

    static override styles = [
        css`
            :host {
                display: grid;
                gap: var(--uui-size-layout-1);
                padding: var(--uui-size-layout-1);
            }

            pre {
                margin: 0;
                padding: var(--uui-size-space-4);
                overflow: auto;
                background: var(--uui-color-surface-alt);
                border-radius: var(--uui-border-radius);
            }

            .error {
                color: var(--uui-color-danger);
            }
        `,
    ];
}

export default PackageTelemetryDashboardElement;

declare global {
    interface HTMLElementTagNameMap {
        'package-telemetry-dashboard': PackageTelemetryDashboardElement;
    }
}
