import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ProductCategoryReadDto, ProductCategoryWriteDto } from '../models/dtos';

@Injectable({ providedIn: 'root' })
export class CategoriesApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/productcategories';

  list(): Observable<ProductCategoryReadDto[]> {
    return this.http.get<ProductCategoryReadDto[]>(this.base);
  }

  create(payload: ProductCategoryWriteDto): Observable<void> {
    return this.http.post<void>(this.base, payload);
  }

  update(id: string, payload: ProductCategoryWriteDto): Observable<void> {
    return this.http.put<void>(`${this.base}/${id}`, payload);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
