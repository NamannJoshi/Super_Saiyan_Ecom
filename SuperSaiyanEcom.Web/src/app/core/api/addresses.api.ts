import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ShippingAddressReadDto, ShippingAddressWriteDto } from '../models/dtos';

@Injectable({ providedIn: 'root' })
export class AddressesApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/shipping-addresses';

  mine(): Observable<ShippingAddressReadDto[]> {
    return this.http.get<ShippingAddressReadDto[]>(this.base);
  }

  create(payload: ShippingAddressWriteDto): Observable<ShippingAddressReadDto> {
    return this.http.post<ShippingAddressReadDto>(this.base, payload);
  }

  update(id: string, payload: ShippingAddressWriteDto): Observable<void> {
    return this.http.put<void>(`${this.base}/${id}`, payload);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
