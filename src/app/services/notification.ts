import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';

export interface AppNotification {
  message: string;
  time: Date;
}

@Injectable({ providedIn: 'root' })
export class NotificationService {
  // Kho chứa danh sách thông báo
  private notificationsSource = new BehaviorSubject<AppNotification[]>([]);
  notifications$ = this.notificationsSource.asObservable();
  
  // Trạng thái chưa đọc (để hiện chấm đỏ)
  private unreadCountSource = new BehaviorSubject<number>(0);
  unreadCount$ = this.unreadCountSource.asObservable();

  // Hàm này để các component khác gọi khi muốn thêm thông báo mới
  addNotification(message: string) {
    const current = this.notificationsSource.value;
    this.notificationsSource.next([{ message, time: new Date() }, ...current]);
    this.unreadCountSource.next(this.unreadCountSource.value + 1);
  }

  // Hàm này gọi khi bấm vào icon chuông
  markAllAsRead() {
    this.unreadCountSource.next(0);
  }
}