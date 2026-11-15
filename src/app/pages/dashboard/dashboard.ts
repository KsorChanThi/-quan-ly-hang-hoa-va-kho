import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './dashboard.html'
})
export class DashboardComponent {
  isLoading: boolean = false; // Đổi thành true nếu muốn xem vòng xoay loading
  
  // Khai báo sẵn biến chờ dữ liệu từ API
  stats: any = {
    totalProducts: 0,
    lowStock: 0
  };
  recentActivities: any[] = [];
}