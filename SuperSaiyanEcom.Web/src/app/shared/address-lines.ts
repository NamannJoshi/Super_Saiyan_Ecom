import { Component, input } from '@angular/core';
import { ShippingAddressWriteDto } from '../core/models/dtos';

/** An address as a few readable lines. */
@Component({
  selector: 'app-address-lines',
  template: `
    @let a = address();
    <div class="leading-snug">
      <div class="font-medium">{{ a.recipientName }}</div>
      <div>{{ a.houseNo }}, {{ a.street }}</div>
      <div>{{ a.city }}, {{ a.state }} {{ a.postalCode }}</div>
      <div>{{ a.country }}</div>
      <div class="text-sm opacity-70">{{ a.phone }}</div>
    </div>
  `,
})
export class AddressLines {
  readonly address = input.required<ShippingAddressWriteDto>();
}
