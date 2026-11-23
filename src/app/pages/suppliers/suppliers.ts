import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';

@Component({
  selector: 'app-suppliers',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './suppliers.html'
})
export class SuppliersComponent implements OnInit {
  isLoading: boolean = true; 
  suppliers: any[] = [];

  newSupplier = { 
    code: '', 
    name: '', 
    phone: '', 
    email: '', 
    status: 'Đang hợp tác' 
  };

  constructor(private http: HttpClient) {}

  ngOnInit(): void {
    this.loadSuppliers();
  }

  // Kéo danh sách nhà cung cấp từ SQL Server
  loadSuppliers(): void {
    this.isLoading = true;
    this.http.get<any[]>('http://localhost:5000/api/suppliers').subscribe({
      next: (data) => {
        this.suppliers = data;
        this.isLoading = false;
      },
      error: (err) => {
        console.error('Lỗi tải danh sách nhà cung cấp:', err);
        this.isLoading = false;
      }
    });
  }

  // Lưu nhà cung cấp mới xuống Backend
  saveSupplier(): void {
    if (!this.newSupplier.code.trim() || !this.newSupplier.name.trim()) {
      alert('Vui lòng nhập đầy đủ Mã và Tên nhà cung cấp!');
      return;
    }

    this.http.post('http://localhost:5000/api/suppliers', this.newSupplier).subscribe({
      next: (res) => {
        alert('Thêm nhà cung cấp thành công!');
        this.resetForm();
        this.loadSuppliers(); // Cập nhật lại bảng ngay lập tức
      },
      error: (err) => {
        console.error('Lỗi khi thêm nhà cung cấp:', err);
        alert('Lỗi kết nối hoặc Backend từ chối lưu!');
      }
    });
  }

  resetForm(): void {
    this.newSupplier = { 
      code: '', 
      name: '', 
      phone: '', 
      email: '', 
      status: 'Đang hợp tác' 
    };
  }
}