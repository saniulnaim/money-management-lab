import { CurrencyPipe, DatePipe, DecimalPipe, NgTemplateOutlet } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { ApiError, toApiError } from '../../../core/api-error';
import { KeyPermissions, PermissionCheck } from '../../../shared/key-permissions/key-permissions';
import { IssuingApiService } from '../issuing-api.service';
import { IssuingBalance, IssuingTopUp } from '../issuing.models';

@Component({
  selector: 'app-top-up-page',
  imports: [ReactiveFormsModule, CurrencyPipe, DatePipe, DecimalPipe, NgTemplateOutlet, KeyPermissions],
  templateUrl: './top-up-page.html',
  styleUrl: './top-up-page.scss',
})
export class TopUpPage implements OnInit {
  private readonly api = inject(IssuingApiService);
  private readonly fb = inject(FormBuilder);

  protected readonly balance = signal<IssuingBalance | null>(null);
  protected readonly balanceLoading = signal(false);
  protected readonly balanceError = signal<ApiError | null>(null);

  protected readonly topUps = signal<IssuingTopUp[]>([]);
  protected readonly listLoading = signal(false);
  protected readonly listError = signal<ApiError | null>(null);

  protected readonly submitting = signal(false);
  protected readonly submitError = signal<ApiError | null>(null);
  protected readonly lastCreated = signal<IssuingTopUp | null>(null);
  protected readonly refreshingId = signal<string | null>(null);

  /** Restricted key permissions this page needs. Stripe "Write" includes "Read". */
  protected readonly permissions = signal<PermissionCheck[]>([
    { code: 'balance_read', name: 'Balance Read', usedFor: 'Show the Issuing balance (GET /v1/balance)', state: 'unknown' },
    {
      code: 'topup_write',
      name: 'Top-ups Write',
      usedFor: 'Create a top-up and sync its status (POST /v1/topups, GET /v1/topups/:id)',
      state: 'unknown',
    },
  ]);
  protected readonly permissionsEditUrl = signal<string | null>(null);

  /** One key per submit attempt; kept only when the request never reached the server (so a retry is safe). */
  private idempotencyKey: string | null = null;

  protected readonly form = this.fb.nonNullable.group({
    amountDollars: [1000, [Validators.required, Validators.min(1), Validators.max(100000)]],
    description: ['Week 3 Issuing test top-up', [Validators.maxLength(200)]],
  });

  ngOnInit(): void {
    this.loadBalance();
    this.loadTopUps();
  }

  protected loadBalance(): void {
    this.balanceLoading.set(true);
    this.balanceError.set(null);
    this.api
      .getBalance()
      .pipe(finalize(() => this.balanceLoading.set(false)))
      .subscribe({
        next: (b) => {
          this.balance.set(b);
          this.markGranted('balance_read');
        },
        error: (e) => this.balanceError.set(this.trackPermissions(toApiError(e))),
      });
  }

  protected loadTopUps(): void {
    this.listLoading.set(true);
    this.listError.set(null);
    this.api
      .listTopUps()
      .pipe(finalize(() => this.listLoading.set(false)))
      .subscribe({
        next: (list) => this.topUps.set(list),
        error: (e) => this.listError.set(toApiError(e)),
      });
  }

  protected submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    const { amountDollars, description } = this.form.getRawValue();
    this.idempotencyKey ??= crypto.randomUUID();

    this.submitting.set(true);
    this.submitError.set(null);
    this.lastCreated.set(null);

    this.api
      .createTopUp(
        {
          amount: Math.round(amountDollars * 100), // dollars → cents
          currency: 'usd',
          description: description.trim() || null,
        },
        this.idempotencyKey,
      )
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe({
        next: (created) => {
          this.idempotencyKey = null;
          this.lastCreated.set(created);
          this.markGranted('topup_write');
          this.loadBalance();
          this.loadTopUps();
        },
        error: (e) => {
          const err = this.trackPermissions(toApiError(e));
          if (err.status !== 0) this.idempotencyKey = null; // server answered → next submit is a new attempt
          this.submitError.set(err);
        },
      });
  }

  protected refresh(topUp: IssuingTopUp): void {
    this.refreshingId.set(topUp.id);
    this.api
      .refreshTopUp(topUp.id)
      .pipe(finalize(() => this.refreshingId.set(null)))
      .subscribe({
        next: (updated) => {
          this.topUps.update((list) => list.map((t) => (t.id === updated.id ? updated : t)));
          this.markGranted('topup_write');
          this.loadBalance();
        },
        error: (e) => this.listError.set(this.trackPermissions(toApiError(e))),
      });
  }

  private markGranted(code: string): void {
    this.permissions.update((list) => list.map((p) => (p.code === code ? { ...p, state: 'granted' } : p)));
  }

  /** Marks every permission Stripe reported as missing (adds it to the list if this page didn't know it). */
  private trackPermissions(err: ApiError): ApiError {
    if (err.missingPermissions.length === 0) return err;

    this.permissions.update((list) => {
      const next = [...list];
      for (const missing of err.missingPermissions) {
        const i = next.findIndex((p) => p.code === missing.code);
        if (i >= 0) next[i] = { ...next[i], state: 'missing' };
        else next.push({ ...missing, usedFor: 'Reported by Stripe for this page', state: 'missing' });
      }
      return next;
    });
    if (err.permissionsEditUrl) this.permissionsEditUrl.set(err.permissionsEditUrl);
    return err;
  }

  /** Stripe amounts are in cents. */
  protected toMajor(amount: number): number {
    return amount / 100;
  }
}
