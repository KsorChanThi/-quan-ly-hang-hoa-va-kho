import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms'; // Bắt buộc thêm để dùng [(ngModel)] cho 3 ô lọc
import { HttpClient, HttpParams } from '@angular/common/http';

@Component({
  selector: 'app-reports',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './reports.html'
})
export class ReportsComponent {
  isLoading: boolean = false;
  hasFiltered: boolean = false; // Đánh dấu người dùng đã bấm lọc hay chưa (để ẩn/hiện dòng chữ nhắc nhở ban đầu)
  reportData: any[] = [];

  // Khai báo object hứng dữ liệu từ 3 ô lọc trên giao diện
  filter = {
    type: 'inventory', // Mặc định khớp với option "Báo cáo tồn kho"
    fromDate: '',
    toDate: ''
  };

  constructor(private http: HttpClient) {}

  // Gắn hàm này vào sự kiện (click)="filterReports()" của nút "Lọc dữ liệu"
  filterReports(): void {
    this.isLoading = true;
    this.hasFiltered = true;

    // Đóng gói các tham số lọc thành Query String (ví dụ: ?type=inventory&fromDate=2026-11-01...)
    let params = new HttpParams().set('type', this.filter.type);
    
    if (this.filter.fromDate) {
      params = params.set('fromDate', this.filter.fromDate);
    }
    if (this.filter.toDate) {
      params = params.set('toDate', this.filter.toDate);
    }

    // Gọi API GET sang .NET kèm theo bộ lọc
    this.http.get<any[]>('http://localhost:5000/api/reports', { params }).subscribe({
      next: (data) => {
        this.reportData = data;
        this.isLoading = false;
      },
      error: (err) => {
        console.error('Lỗi tải dữ liệu báo cáo:', err);
        this.isLoading = false;
        alert('Lỗi kết nối hoặc không thể lấy dữ liệu báo cáo!');
      }
    });
  }
}