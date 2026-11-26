import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ProductService } from './product.service';

describe('ProductService', () => {
  it('queries the paginated .NET catalog', () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const http = TestBed.inject(HttpTestingController);
    const service = TestBed.inject(ProductService);
    service.browse(2, 'coffee', 'home-living', 'price-asc').subscribe(result => expect(result.total).toBe(20));
    const request = http.expectOne(req => req.url === '/api/products' && req.params.get('page') === '2');
    expect(request.request.params.get('search')).toBe('coffee');
    expect(request.request.params.get('category')).toBe('home-living');
    expect(request.request.params.get('sort')).toBe('price-asc');
    request.flush({ items: [], pageNumber: 2, pageSize: 12, total: 20 });
    http.verify();
  });
});
