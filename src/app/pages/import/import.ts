import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-import',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './import.html'
})
export class ImportComponent {
  isLoading: boolean = false;
  importList: any[] = []; // Mảng rỗng chờ API
}