document.addEventListener("DOMContentLoaded", () => {
    const addToCart = async (id, size = "M") => {
        const response = await fetch("/Cart/AddToCart", {
            method: "POST",
            headers: { "Content-Type": "application/x-www-form-urlencoded" },
            body: `id=${id}&size=${size}`
        });
        const data = await response.json();
        if (data.success) {
            alert("🛒 Đã thêm vào giỏ hàng!");
            document.getElementById("cartCount").textContent = data.totalItems;
        }
    };

    window.addToCart = addToCart;
});
