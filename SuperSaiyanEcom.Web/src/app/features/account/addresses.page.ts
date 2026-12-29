import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { filter, Observable, switchMap } from 'rxjs';
import { AddressesApi } from '../../core/api/addresses.api';
import { ShippingAddressReadDto, ShippingAddressWriteDto } from '../../core/models/dtos';
import { NotificationService } from '../../core/notify/notification.service';
import { AddressLines } from '../../shared/address-lines';
import { ConfirmService } from '../../shared/confirm-dialog';
import { EmptyState, Spinner } from '../../shared/states';
import { AddressForm } from './address-form';

/** 'new' while adding, an address id while editing it. */
type Editing = 'new' | string | null;

@Component({
  selector: 'app-addresses-page',
  imports: [MatButtonModule, MatIconModule, AddressForm, AddressLines, EmptyState, Spinner],
  template: `
    <div class="mx-auto max-w-3xl">
      <div class="mb-6 flex items-center justify-between">
        <h1 class="text-3xl font-semibold tracking-tight">Addresses</h1>
        @if (editing() !== 'new') {
          <button mat-flat-button (click)="editing.set('new')"><mat-icon>add</mat-icon> Add address</button>
        }
      </div>

      @if (editing() === 'new') {
        <div class="mb-6 rounded-xl border border-black/10 p-4">
          <h2 class="mb-3 font-medium">New address</h2>
          <app-address-form [busy]="saving()" (saved)="create($event)" (cancelled)="editing.set(null)" />
        </div>
      }

      @if (addresses() === null) {
        <app-spinner />
      } @else if (!addresses()!.length && editing() !== 'new') {
        <app-empty-state icon="home" title="No saved addresses" message="Add one now, or during checkout." />
      } @else {
        <div class="grid gap-4 sm:grid-cols-2">
          @for (address of addresses(); track address.id) {
            <div class="rounded-xl border border-black/10 p-4" [class.sm:col-span-2]="editing() === address.id">
              @if (editing() === address.id) {
                <app-address-form [value]="address" [busy]="saving()" (saved)="update(address.id, $event)" (cancelled)="editing.set(null)" />
              } @else {
                <app-address-lines [address]="address" />
                <div class="mt-3 flex gap-1">
                  <button mat-button (click)="editing.set(address.id)">Edit</button>
                  <button mat-button (click)="remove(address)">Delete</button>
                </div>
              }
            </div>
          }
        </div>
      }
    </div>
  `,
})
export class AddressesPage {
  private readonly api = inject(AddressesApi);
  private readonly notify = inject(NotificationService);
  private readonly confirm = inject(ConfirmService);

  protected readonly addresses = signal<ShippingAddressReadDto[] | null>(null);
  protected readonly editing = signal<Editing>(null);
  protected readonly saving = signal(false);

  constructor() {
    this.load();
  }

  protected create(payload: ShippingAddressWriteDto): void {
    this.save(this.api.create(payload), 'Address added.');
  }

  protected update(id: string, payload: ShippingAddressWriteDto): void {
    this.save(this.api.update(id, payload), 'Address updated.');
  }

  protected remove(address: ShippingAddressReadDto): void {
    this.confirm
      .ask({ title: 'Delete this address?', message: `${address.recipientName}, ${address.city}`, confirmText: 'Delete' })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.delete(address.id)),
      )
      .subscribe(() => {
        this.notify.success('Address deleted.');
        this.load();
      });
  }

  private save(action: Observable<unknown>, message: string): void {
    this.saving.set(true);
    action.subscribe({
      next: () => {
        this.saving.set(false);
        this.editing.set(null);
        this.notify.success(message);
        this.load();
      },
      error: () => this.saving.set(false),
    });
  }

  private load(): void {
    this.api.mine().subscribe((list) => this.addresses.set(list));
  }
}
