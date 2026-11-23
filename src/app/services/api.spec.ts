import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApiService } from './api';
import { environment } from '../../environments/environment';

describe('ApiService (Kiểm thử kết nối Backend)', () => {
  let service: ApiService;
  let httpMock: HttpTestingController;
  const baseUrl = environment.apiUrl;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        ApiService,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(ApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('1. Nên khởi tạo ApiService thành công', () => {
    expect(service).toBeTruthy();
  });

  it('2. Nên gọi đúng API GET danh sách sản phẩm và nhận dữ liệu trả về', () => {
    const mockProducts = [
      { id: 1, code: 'SP01', name: 'Sữa tươi Vinamilk', price: 32000 },
      { id: 2, code: 'SP02', name: 'Mì Hảo Hảo', price: 4500 }
    ];

    service.getProducts().subscribe((data: any) => {
      expect(data.length).toBe(2);
      expect(data).toEqual(mockProducts);
    });

    const req = httpMock.expectOne(`${baseUrl}/products`);
    expect(req.request.method).toBe('GET');
    req.flush(mockProducts);
  });

  it('3. Nên gọi đúng API POST tạo danh mục mới với dữ liệu gửi kèm (Body)', () => {
    const newCategory = { name: 'Đồ uống giải khát' };
    const mockResponse = { id: 10, name: 'Đồ uống giải khát', message: 'Thành công' };

    service.createCategory(newCategory).subscribe((res: any) => {
      expect(res.id).toBe(10);
      expect(res.name).toBe('Đồ uống giải khát');
    });

    const req = httpMock.expectOne(`${baseUrl}/categories`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(newCategory);
    req.flush(mockResponse);
  });
});