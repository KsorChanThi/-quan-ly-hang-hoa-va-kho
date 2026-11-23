import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './dashboard.html'
})
export class DashboardComponent implements OnInit {
  isLoading: boolean = true;
  
  stats: any = {
    totalProducts: 0,
    lowStock: 0
  };
  recentActivities: any[] = [];

  constructor(private http: HttpClient) {}

  ngOnInit(): void {
    this.loadDashboardData();
  }

  loadDashboardData(): void {
    this.isLoading = true;

    // Gọi API lấy dữ liệu tổng quan từ .NET (đổi lại đường dẫn nếu Controller bên .NET đặt tên khác)
    this.http.get<any>('http://localhost:5000/api/dashboard').subscribe({
      next: (res) => {
        // Gán dữ liệu từ Backend trả về (dùng toán tử ?? hoặc || để tránh lỗi undefined nếu DB trống)
        this.stats = {
          totalProducts: res.totalProducts ?? 0,
          lowStock: res.lowStock ?? 0
        };
        this.recentActivities = res.recentActivities ?? [];
        this.isLoading = false;
      },
      error: (err) => {
        console.error('Lỗi tải dữ liệu Dashboard:', err);
        this.isLoading = false; // Luôn tắt loading kể cả khi API lỗi
      }
    });
  }
}