import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-settings',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './settings.html'
})
export class SettingsComponent {
  isLoading = false;
  
  // Khai báo sẵn object chứa thông tin cửa hàng chờ API
  storeInfo = {
    name: '',
    address: '',
    phone: ''
  };
}