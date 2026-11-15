import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-reports',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './reports.html'
})
export class ReportsComponent {
  isLoading: boolean = false;
  reportData: any[] = []; // Biến chờ dữ liệu sau khi bấm nút "Lọc dữ liệu"
}