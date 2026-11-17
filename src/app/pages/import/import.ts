import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-import',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './import.html'
})
export class ImportComponent {
  isLoading: boolean = false;
  importList: any[] = []; // Mảng rỗng chờ API

  newImport = { 
    code: '', 
    date: '', 
    supplierId: '', 
    total: 0, 
    status: 'Hoàn thành' // Thêm cái này
  };
  saveImport() {
    console.log('Phiếu nhập kho:', this.newImport);
    alert('Tạo phiếu nhập thành công!');
  }

}