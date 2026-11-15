import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-suppliers',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './suppliers.html'
})
export class SuppliersComponent {
  isLoading: boolean = false; 
  suppliers: any[] = []; // Mảng rỗng chờ API
}