import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';

@Component({
  selector: 'app-import',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './import.html'
})
export class ImportComponent implements OnInit {
  isLoading: boolean = true;
  importList: any[] = [];
  suppliers: any[] = []; // Mảng chứa danh sách nhà cung cấp để chọn trong form

  newImport = { 
    code: '', 
    date: '', 
    supplierId: '', 
    total: 0, 
    status: 'Hoàn thành'
  };

  constructor(private http: HttpClient) {}

  ngOnInit(): void {
    this.loadImports();
    this.loadSuppliers(); // Tải sẵn danh sách nhà cung cấp khi mở trang
  }

  // 1. Lấy danh sách phiếu nhập từ Database
  loadImports(): void {
    this.isLoading = true;
    this.http.get<any[]>('http://localhost:5000/api/imports').subscribe({
      next: (data) => {
        this.importList = data;
        this.isLoading = false;
      },
      error: (err) => {
        console.error('Lỗi tải danh sách nhập kho:', err);
        this.isLoading = false;
      }
    });
  }

  // 2. Lấy danh sách nhà cung cấp cho ô chọn (dropdown)
  loadSuppliers(): void {
    this.http.get<any[]>('http://localhost:5000/api/suppliers').subscribe({
      next: (data) => {
        this.suppliers = data;
      },
      error: (err) => {
        console.error('Lỗi tải danh sách nhà cung cấp:', err);
      }
    });
  }

  // 3. Lưu phiếu nhập mới xuống Backend
  saveImport(): void {
    if (!this.newImport.code.trim() || !this.newImport.date || !this.newImport.supplierId) {
      alert('Vui lòng nhập Mã phiếu, Ngày nhập và chọn Nhà cung cấp!');
      return;
    }

    // Chú ý: Giá trị lấy từ thẻ <select> trong HTML thường là string, 
    // ép kiểu Number(this.newImport.supplierId) để tránh lỗi 400 Bad Request bên .NET nếu cột ID là kiểu int
    const payload = {
      ...this.newImport,
      supplierId: Number(this.newImport.supplierId)
    };

    this.http.post('http://localhost:5000/api/imports', payload).subscribe({
      next: (res) => {
        alert('Tạo phiếu nhập thành công!');
        this.resetForm();
        this.loadImports(); // Cập nhật lại bảng ngay lập tức
      },
      error: (err) => {
        console.error('Lỗi khi tạo phiếu nhập:', err);
        alert('Lỗi kết nối hoặc Backend từ chối lưu!');
      }
    });
  }

  resetForm(): void {
    this.newImport = { 
      code: '', 
      date: '', 
      supplierId: '', 
      total: 0, 
      status: 'Hoàn thành' 
    };
  }
}