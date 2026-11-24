import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { InventoryComponent } from './inventory';

describe('InventoryComponent', () => {
  let component: InventoryComponent;
  let fixture: ComponentFixture<InventoryComponent>;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [InventoryComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(InventoryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    http.expectOne(req => req.url.endsWith('/categories'))
      .flush({ duLieu: [], tongKetQua: 0, trang: 1, kichThuoc: 100 });
    http.expectOne(req => req.url.endsWith('/inventory'))
      .flush({ duLieu: [], tongKetQua: 0, trang: 1, kichThuoc: 10 });
    http.expectOne(req => req.url.endsWith('/inventory/summary')).flush({
      tongSanPham: 0, dangKinhDoanh: 0, duHang: 0, tonThap: 0, hetHang: 0,
      tongCanhBao: 0, batThuongDangKinhDoanh: 0, tongBatThuong: 0,
    });
  });

  afterEach(() => http.verify());

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
