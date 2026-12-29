import { CurrencyPipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { OrderDto } from '../core/models/dtos';
import { AddressLines } from './address-lines';

/** Line items + delivery address of one order (used by My orders and the admin order list). */
@Component({
  selector: 'app-order-details',
  imports: [CurrencyPipe, RouterLink, AddressLines],
  template: `
    @let o = order();
    <div class="grid gap-6 md:grid-cols-[1fr_260px]">
      <table class="w-full text-sm">
        <thead class="text-left opacity-70">
          <tr>
            <th class="pb-2 font-medium">Item</th>
            <th class="pb-2 text-right font-medium">Qty</th>
            <th class="pb-2 text-right font-medium">Price</th>
            <th class="pb-2 text-right font-medium">Total</th>
          </tr>
        </thead>
        <tbody>
          @for (item of o.orderItems; track item.productId) {
            <tr class="border-t border-black/10">
              <td class="py-2"><a [routerLink]="['/products', item.productId]">{{ item.productName }}</a></td>
              <td class="py-2 text-right tabular-nums">{{ item.quantity }}</td>
              <td class="py-2 text-right tabular-nums">{{ item.unitPrice | currency }}</td>
              <td class="py-2 text-right tabular-nums">{{ item.lineTotal | currency }}</td>
            </tr>
          }
        </tbody>
        <tfoot>
          <tr class="border-t border-black/20 font-semibold">
            <td class="pt-2" colspan="3">Total</td>
            <td class="pt-2 text-right tabular-nums">{{ o.totalPrice | currency }}</td>
          </tr>
        </tfoot>
      </table>

      <div>
        <h4 class="mb-1 text-sm font-medium opacity-70">Deliver to</h4>
        @if (o.shipTo) {
          <app-address-lines [address]="o.shipTo" />
        } @else {
          <p class="text-sm opacity-70">No address recorded.</p>
        }
      </div>
    </div>
  `,
})
export class OrderDetails {
  readonly order = input.required<OrderDto>();
}
