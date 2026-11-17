import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-products',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './products.html',
  styleUrls: ['./products.css']
})
export class ProductsComponent implements OnInit {
  products: any[] = [];
  isLoading: boolean = true;

  newProduct = { 
    imageFile: null as any, 
    code: '', 
    name: '', 
    price: 0, 
    status: 'Đang kinh doanh' 
  };

  onFileSelected(event: any) {
    const file = event.target.files[0];
    if (file) {
      this.newProduct.imageFile = file;
    }
  }

  saveProduct() {
    console.log('Dữ liệu form:', this.newProduct);
    alert('Thêm sản phẩm thành công!');
    // Sau này gọi API upload file + data ở đây
  }

  ngOnInit() {
    this.isLoading = true;
    // Giả lập chờ kết nối Database 1.5 giây
    setTimeout(() => {
      this.products = []; // Trả về rỗng theo yêu cầu
      this.isLoading = false;
    }, 1500);
  }
}