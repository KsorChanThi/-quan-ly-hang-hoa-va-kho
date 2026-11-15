import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-products',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './products.html',
  styleUrls: ['./products.css']
})
export class ProductsComponent implements OnInit {
  products: any[] = [];
  isLoading: boolean = true;

  ngOnInit() {
    this.isLoading = true;
    // Giả lập chờ kết nối Database 1.5 giây
    setTimeout(() => {
      this.products = []; // Trả về rỗng theo yêu cầu
      this.isLoading = false;
    }, 1500);
  }
}