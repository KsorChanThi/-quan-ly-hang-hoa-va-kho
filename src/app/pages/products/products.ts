import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http'; // Nhớ thêm HttpClientModule ở file config nhé

@Component({
  selector: 'app-products',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './products.html',
  styleUrls: ['./products.css']
})
export class ProductsComponent implements OnInit {
  products: any[] = [];
  isLoading: boolean = true;

  newProduct = { 
    imageFile: null as any, 
    code: '', 
    name: '', 
    price: 0, 
    status: 'Đang kinh doanh' 
  };

  // Tiêm HttpClient vào để gọi API (hoặc dùng ApiService của mày nếu đã tạo riêng)
  constructor(private http: HttpClient) {}

  onFileSelected(event: any) {
    const file = event.target.files[0];
    if (file) {
      this.newProduct.imageFile = file;
    }
  }

  saveProduct() {
    // Vì có đính kèm file ảnh, mày BẮT BUỘC phải dùng FormData thay vì JSON thông thường
    const formData = new FormData();
    formData.append('code', this.newProduct.code);
    formData.append('name', this.newProduct.name);
    formData.append('price', this.newProduct.price.toString());
    formData.append('status', this.newProduct.status);
    
    if (this.newProduct.imageFile) {
      formData.append('imageFile', this.newProduct.imageFile);
    }

    // Gọi API POST sang .NET để lưu vào SQL Server
    this.http.post('http://localhost:5000/api/products', formData).subscribe({
      next: (res) => {
        alert('Thêm sản phẩm thành công!');
        this.loadProducts(); // Refresh lại cái bảng ngay lập tức
      },
      error: (err) => {
        console.error('Lỗi khi thêm SP:', err);
        alert('Lỗi kết nối hoặc Backend từ chối lưu!');
      }
    });
  }

  ngOnInit() {
    this.loadProducts();
  }

  // Tách riêng hàm load data để tái sử dụng sau khi thêm/xóa/sửa
  loadProducts() {
    this.isLoading = true;
    
    // Gọi API GET lấy data thật từ Database
    this.http.get<any[]>('http://localhost:5000/api/products').subscribe({
      next: (data) => {
        this.products = data;
        this.isLoading = false;
      },
      error: (err) => {
        console.error('Lỗi kéo dữ liệu từ DB:', err);
        this.isLoading = false; // Bị lỗi kết nối cũng phải tắt vòng xoay
      }
    });
  }
}