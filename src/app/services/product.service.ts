import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { map } from 'rxjs';
import { Product } from '../models/product.model';

export interface ProductPage {
  items: Product[];
  pageNumber: number;
  pageSize: number;
  total: number;
}

@Injectable({ providedIn: 'root' })
export class ProductService {
  constructor(private readonly http: HttpClient) {}

  browse(page = 1, search = '', category = '', sort = '') {
    const params = new HttpParams().set('page', page).set('search', search)
      .set('category', category).set('sort', sort);
    return this.http.get<ProductPage>('/api/products', { params });
  }

  getProducts() { return this.browse().pipe(map(page => page.items)); }
  getProductById(id: number) { return this.http.get<Product>('/api/products/' + id); }
  categories() { return this.http.get<{ name: string; slug: string }[]>('/api/categories'); }
}
