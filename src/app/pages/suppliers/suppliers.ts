import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-suppliers',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './suppliers.html'
})
export class SuppliersComponent {
  isLoading: boolean = false; 
  suppliers: any[] = []; // Mảng rỗng chờ API

  newSupplier = { code: '', name: '', phone: '', email: '', status: 'Đang hợp tác' };

  saveSupplier() {
    console.log('Thêm nhà cung cấp:', this.newSupplier);
    alert('Thêm nhà cung cấp thành công!');
  }
}