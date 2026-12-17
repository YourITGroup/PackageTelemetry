import { umbHttpClient } from '@umbraco-cms/backoffice/http-client';
import { tryExecute } from '@umbraco-cms/backoffice/resources';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';

export interface PackageTelemetryPackageStatus {
    id: string;
    version: string;
    disabled: boolean;
}

export interface PackageTelemetryLastSend {
    attemptedUtc: string;
    succeeded: boolean;
    outcome: string;
}

/** What `GET /umbraco/management/api/v1/package-telemetry/status` returns. */
export interface PackageTelemetryStatus {
    umbracoLevel: string;
    willSend: boolean;
    blockReason: string | null;
    packages: PackageTelemetryPackageStatus[];
    nextReport: string | null;
    lastSend: PackageTelemetryLastSend | null;
}

export const STATUS_URL = '/umbraco/management/api/v1/package-telemetry/status';

/**
 * Reads the status with the backoffice's own client, so the request carries the signed-in user's
 * token. Rejects on any failure; notifications are off because the dashboard shows its own error.
 */
export async function fetchPackageTelemetryStatus(host: UmbControllerHost): Promise<PackageTelemetryStatus> {
    const call = umbHttpClient.get({ security: [{ scheme: 'bearer', type: 'http' }], url: STATUS_URL });
    const { data, error } = await tryExecute(host, call, { disableNotifications: true });
    if (error) throw error;
    return data as PackageTelemetryStatus;
}
