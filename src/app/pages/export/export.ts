import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-export',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './export.html'
})
export class ExportComponent {
  isLoading: boolean = false;
  exportList: any[] = []; // Mảng rỗng chờ API
}