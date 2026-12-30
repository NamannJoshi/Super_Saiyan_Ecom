import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { silent } from '../http/http-context';
import { CursorResult, ProductDetailDto, ProductReadDto, ProductWriteDto } from '../models/dtos';

@Injectable({ providedIn: 'root' })
export class ProductsApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/products';

  /** Public catalogue: newest first, or hybrid search ranking when `search` is set. */
  catalog(search: string, cursor: string | null, limit = 20): Observable<CursorResult<ProductReadDto>> {
    let params = new HttpParams().set('limit', limit);
    if (search) params = params.set('search', search);
    if (cursor) params = params.set('cursor', cursor);
    return this.http.get<CursorResult<ProductReadDto>>(this.base, { params });
  }

  /** Admin: every product, inactive included. */
  manage(cursor: string | null, limit = 20): Observable<CursorResult<ProductReadDto>> {
    let params = new HttpParams().set('limit', limit);
    if (cursor) params = params.set('cursor', cursor);
    return this.http.get<CursorResult<ProductReadDto>>(`${this.base}/manage`, { params });
  }

  /** Includes up to 10 similar and 10 frequently-bought-together products. The caller renders not-found itself. */
  get(id: string): Observable<ProductDetailDto> {
    return this.http.get<ProductDetailDto>(`${this.base}/${id}`, { context: silent() });
  }

  /** Admin edit form: inactive included, never cached. The caller renders not-found itself. */
  getForManage(id: string): Observable<ProductReadDto> {
    return this.http.get<ProductReadDto>(`${this.base}/manage/${id}`, { context: silent() });
  }

  create(payload: ProductWriteDto): Observable<void> {
    return this.http.post<void>(this.base, payload);
  }

  update(id: string, payload: ProductWriteDto): Observable<void> {
    return this.http.put<void>(`${this.base}/${id}`, payload);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
