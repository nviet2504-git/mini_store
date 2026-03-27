async function loadAdminDashboardPage() {
    if (!localStorage.getItem("token") || localStorage.getItem("role") !== "Admin") {
        goHome();
        return;
    }

    try {
        const data = await apiJson("/admin/stats");
        document.getElementById("stat-revenue").textContent = "$" + data.totalRevenue.toLocaleString();
        document.getElementById("stat-orders").textContent = data.totalOrders;
        document.getElementById("stat-customers").textContent = data.totalCustomers;

        const lowStock = document.getElementById("low-stock-list");
        if (!data.lowStockItems.length) {
            lowStock.innerHTML = "<tr><td colspan='2' style='padding:0.7rem 0;'>No low-stock products.</td></tr>";
        } else {
            lowStock.innerHTML = data.lowStockItems.map((i) => `
                <tr>
                    <td style="padding:0.4rem 0;">${i.name}</td>
                    <td style="padding:0.4rem 0;"><strong style="color:var(--danger);">${i.stock}</strong></td>
                </tr>`).join("");
        }

        const statuses = data.orderStatusSummary;
        const max = Math.max(...Object.values(statuses), 1);
        document.getElementById("status-summary").innerHTML = Object.entries(statuses).map(([status, count]) => `
            <div>
                <div style="display:flex;justify-content:space-between;font-size:0.85rem;">
                    <span>${status}</span><strong>${count}</strong>
                </div>
                <div style="background:#e2e8f0;height:8px;border-radius:8px;overflow:hidden;">
                    <div style="width:${(count / max) * 100}%;height:100%;background:linear-gradient(135deg,var(--blue-600),var(--cyan-400));"></div>
                </div>
            </div>`).join("");
    } catch {
        alert("Cannot load dashboard.");
    }
}

document.addEventListener("DOMContentLoaded", loadAdminDashboardPage);
