import { Component, effect, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { ShippingAddressWriteDto } from '../../core/models/dtos';

/** Address editor shared by the addresses page and checkout. Limits mirror ShippingAddressWriteDto. */
@Component({
  selector: 'app-address-form',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  template: `
    <form [formGroup]="form" (ngSubmit)="submit()" class="grid grid-cols-1 gap-x-4 gap-y-1 sm:grid-cols-2">
      <mat-form-field>
        <mat-label>Recipient name</mat-label>
        <input matInput formControlName="recipientName" autocomplete="name" maxlength="200" />
        <mat-error>Required.</mat-error>
      </mat-form-field>
      <mat-form-field>
        <mat-label>Phone</mat-label>
        <input matInput type="tel" formControlName="phone" autocomplete="tel" maxlength="32" />
        <mat-error>Enter a valid phone number.</mat-error>
      </mat-form-field>
      <mat-form-field>
        <mat-label>House / flat no.</mat-label>
        <input matInput formControlName="houseNo" maxlength="64" />
        <mat-error>Required.</mat-error>
      </mat-form-field>
      <mat-form-field>
        <mat-label>Street</mat-label>
        <input matInput formControlName="street" autocomplete="address-line1" maxlength="256" />
        <mat-error>Required.</mat-error>
      </mat-form-field>
      <mat-form-field>
        <mat-label>City</mat-label>
        <input matInput formControlName="city" autocomplete="address-level2" maxlength="128" />
        <mat-error>Required.</mat-error>
      </mat-form-field>
      <mat-form-field>
        <mat-label>State</mat-label>
        <input matInput formControlName="state" autocomplete="address-level1" maxlength="128" />
        <mat-error>Required.</mat-error>
      </mat-form-field>
      <mat-form-field>
        <mat-label>Postal code</mat-label>
        <input matInput formControlName="postalCode" autocomplete="postal-code" maxlength="16" />
        <mat-error>Required.</mat-error>
      </mat-form-field>
      <mat-form-field>
        <mat-label>Country</mat-label>
        <input matInput formControlName="country" autocomplete="country-name" maxlength="64" />
        <mat-error>Required.</mat-error>
      </mat-form-field>

      <div class="flex gap-2 sm:col-span-2">
        <button mat-flat-button type="submit" [disabled]="busy()">{{ submitText() }}</button>
        <button mat-button type="button" (click)="cancelled.emit()">Cancel</button>
      </div>
    </form>
  `,
})
export class AddressForm {
  /** Prefills the form (editing); omit for a new address. */
  readonly value = input<ShippingAddressWriteDto | null>(null);
  readonly submitText = input('Save address');
  readonly busy = input(false);
  readonly saved = output<ShippingAddressWriteDto>();
  readonly cancelled = output<void>();

  private readonly required = (max: number) => ['', [Validators.required, Validators.maxLength(max)]];

  protected readonly form = inject(FormBuilder).nonNullable.group({
    recipientName: this.required(200),
    phone: ['', [Validators.required, Validators.maxLength(32), Validators.pattern(/^\+?[0-9\s\-()]{6,}$/)]],
    houseNo: this.required(64),
    street: this.required(256),
    city: this.required(128),
    state: this.required(128),
    postalCode: this.required(16),
    country: ['India', [Validators.required, Validators.maxLength(64)]],
  });

  constructor() {
    effect(() => {
      const value = this.value();
      if (value) this.form.patchValue(value);
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const raw = this.form.getRawValue();
    this.saved.emit(
      Object.fromEntries(Object.entries(raw).map(([k, v]) => [k, v.trim()])) as unknown as ShippingAddressWriteDto,
    );
  }
}
