import { Component, computed, input } from '@angular/core';

export type PermissionState = 'unknown' | 'granted' | 'missing';

export interface PermissionCheck {
  /** Stripe permission code, e.g. "balance_read". */
  code: string;
  /** Dashboard label, e.g. "Balance Read". */
  name: string;
  /** What this page uses it for. */
  usedFor: string;
  state: PermissionState;
}

/** Shows which restricted-key permissions a page needs, and which ones Stripe reported as missing. */
@Component({
  selector: 'app-key-permissions',
  templateUrl: './key-permissions.html',
  styleUrl: './key-permissions.scss',
})
export class KeyPermissions {
  readonly permissions = input.required<PermissionCheck[]>();
  readonly editUrl = input<string | null>(null);

  protected readonly missingCount = computed(() => this.permissions().filter((p) => p.state === 'missing').length);
  protected readonly link = computed(() => this.editUrl() ?? 'https://dashboard.stripe.com/test/apikeys');

  protected label(state: PermissionState): string {
    return { unknown: 'Not checked', granted: 'Granted', missing: 'Missing' }[state];
  }
}
