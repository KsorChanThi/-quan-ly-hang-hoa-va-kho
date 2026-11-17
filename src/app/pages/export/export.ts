import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-export',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './export.html'
})
export class ExportComponent {
  isLoading: boolean = false;
  exportList: any[] = []; // Mảng rỗng chờ API

  newExport = { 
    code: '', 
    date: '', 
    reason: '', 
    totalQuantity: 0, 
    status: 'Hoàn thành' // Thêm cái này
  };
  
  saveExport() {
    console.log('Phiếu xuất kho:', this.newExport);
    alert('Tạo phiếu xuất thành công!');
  }
}