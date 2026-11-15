import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-inventory',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './inventory.html'
})
export class InventoryComponent implements OnInit {
  inventories: any[] = [];
  isLoading: boolean = true;

  ngOnInit(): void {
    this.fetchInventory();
  }

  fetchInventory() {
    this.isLoading = true;
    
    // TODO: Chờ kết nối API thực tế
    setTimeout(() => {
      this.inventories = []; // Gán rỗng khi chưa có DB
      this.isLoading = false;
    }, 800);
  }
}