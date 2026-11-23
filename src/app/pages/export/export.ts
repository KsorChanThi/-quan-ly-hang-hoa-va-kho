import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';

@Component({
  selector: 'app-export',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './export.html'
})
export class ExportComponent implements OnInit {
  isLoading: boolean = true;
  exportList: any[] = [];

  newExport = { 
    code: '', 
    date: '', 
    reason: '', 
    totalQuantity: 0, 
    status: 'Hoàn thành'
  };

  constructor(private http: HttpClient) {}

  ngOnInit(): void {
    this.loadExports();
  }

  // Kéo danh sách phiếu xuất từ Database
  loadExports(): void {
    this.isLoading = true;
    // Sửa lại đường dẫn nếu Controller bên .NET đặt tên khác (vd: api/export-receipts)
    this.http.get<any[]>('http://localhost:5000/api/exports').subscribe({
      next: (data) => {
        this.exportList = data;
        this.isLoading = false;
      },
      error: (err) => {
        console.error('Lỗi tải danh sách xuất kho:', err);
        this.isLoading = false;
      }
    });
  }
  
  // Gửi phiếu xuất mới xuống Backend
  saveExport(): void {
    if (!this.newExport.code.trim() || !this.newExport.date) {
      alert('Vui lòng nhập đầy đủ Mã phiếu và Ngày xuất!');
      return;
    }

    this.http.post('http://localhost:5000/api/exports', this.newExport).subscribe({
      next: (res) => {
        alert('Tạo phiếu xuất thành công!');
        this.resetForm();
        this.loadExports(); // Cập nhật lại bảng ngay lập tức
      },
      error: (err) => {
        console.error('Lỗi khi tạo phiếu xuất:', err);
        alert('Lỗi kết nối hoặc Backend từ chối lưu!');
      }
    });
  }

  resetForm(): void {
    this.newExport = { 
      code: '', 
      date: '', 
      reason: '', 
      totalQuantity: 0, 
      status: 'Hoàn thành' 
    };
  }
}