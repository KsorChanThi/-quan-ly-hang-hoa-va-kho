import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { NotificationService } from '../../services/notification';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './admin.html'
})
export class AdminComponent {
  router = inject(Router);
  notificationService = inject(NotificationService);

  // Biến điều khiển bật/tắt Dropdown
  showNotifMenu = false;
  showAdminMenu = false;

  toggleNotifMenu() {
    this.showNotifMenu = !this.showNotifMenu;
    this.showAdminMenu = false; // Tắt menu kia nếu đang mở
    if (this.showNotifMenu) {
      this.notificationService.markAllAsRead(); // Xóa chấm đỏ khi mở
    }
  }

  toggleAdminMenu() {
    this.showAdminMenu = !this.showAdminMenu;
    this.showNotifMenu = false; // Tắt menu kia nếu đang mở
  }

  logout() {
    localStorage.removeItem('jwt_token'); // Xóa token
    this.router.navigate(['/login']); // Trở về trang đăng nhập
  }
}