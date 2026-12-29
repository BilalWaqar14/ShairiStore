# Cloud Hosting & Infrastructure Proposal
**Internal Inventory Management System (`shairisons.pk`)**  
*Prepared for Management & Technical Review*

* **Provider:** TezHost Pakistan
* **Application Stack:** React UI, .NET Core APIs, MySQL Database & File Storage
* **Target Domain:** `www.shairisons.pk`

---

## 1. Executive Summary (Business & Client Overview)
To launch our internal inventory management software securely online, we only need to purchase **two core items**: a dedicated Windows Cloud Server and our official `.pk` domain name. Rather than overpaying for enterprise-grade servers built for thousands of public shoppers, starting with TezHost's **Cloud 2** tier gives us full security, fast performance, and document/image upload capabilities while keeping monthly costs low.

### Key Business Benefits of Starting with Cloud 2
* **Cost-Effective Launch:** Saves **PKR 3,900/month** (PKR 46,800/year) compared to higher tiers while meeting 100% of our current operational needs.
* **Zero-Downtime Upgrade Path:** Because it is a cloud virtual server, we can seamlessly upgrade to a larger plan in minutes if our team or file storage grows—without reinstalling software or losing data.
* **No Hidden Software Fees:** Database software (MySQL) and HTTPS security certificates (SSL) are configured using free, industry-standard tools—saving extra licensing expenses.

---

## 2. Required Purchases & Cost Breakdown (TezHost)
Below are the exact resources to purchase from TezHost (billing currency set to PKR for local bank/card payment):

| Resource to Purchase | Billing Type | TezHost Store Category | Selected Plan & Specifications | Cost (PKR / USD) |
| :--- | :--- | :--- | :--- | :--- |
| **1. Windows Cloud Server** | Monthly Recurring | Cloud Server *(Select Windows Server OS)* | **Cloud 2 Plan:** 2 vCPU Cores, 4 GB RAM, 40 GB NVMe SSD Storage, 20 TB Monthly Bandwidth, Dedicated IP | **PKR 5,100 / month** *($17 / month)* |
| **2. Public Domain Name** | 2-Year Registration | Register a New Domain | **`shairisons.pk`** — Official PKNIC domain (2-year minimum registration required by registry) | **PKR 3,600** *(for 2 years)* *($16 for 2 years)* |
| **3. Database & SSL Security** | Included / Free | Configured on Cloud Server *(No separate purchase)* | **MySQL Community Server** (Database) + **Let's Encrypt / Cloudflare** (Free HTTPS SSL) | **PKR 0** *($0)* |
| **Total Initial Outlay** | **Month 1 + 2 Yrs Domain** | — | *Ongoing operational cost after Month 1 is strictly **PKR 5,100 / month**.* | **PKR 8,700** *($33 USD)* |

---

## 3. Why Cloud 2 Is Ideal for Our Startup (Non-Technical Rationale)
* **Built for Internal Team Traffic:** Unlike a public e-commerce store handling thousands of simultaneous visitors, our inventory portal is used exclusively by internal staff. Two processor cores (2 vCPU) and 4 GB of memory easily handle daily stock updates, invoicing, and reporting without slowdowns.
* **Ample Capacity for File Uploads & Downloads:** After installing Windows Server (~20–22 GB), approximately **16–18 GB of high-speed NVMe SSD space** remains available—enough to store tens of thousands of product photos, PDF invoices, and Excel spreadsheets, backed by 20 TB of monthly transfer bandwidth.
* **Full Data Privacy & Control:** Shared web hosting mixes our files with other companies' websites. A dedicated Cloud Server isolates our inventory records and uploaded files on a private Windows environment with restricted firewall access.

---

## 4. Technical Architecture & CTO Optimization Notes
**Deployment Blueprint & Resource Management on Cloud 2 (4 GB RAM / 40 GB SSD):**

* **Web Server & Reverse Proxy (IIS):** Windows Internet Information Services (IIS) will serve the compiled React production build on `www.shairisons.pk` and reverse-proxy API routes to the **.NET Core Hosting Bundle** (~300–500 MB RAM footprint).
* **MySQL Memory Tuning:** Windows Server OS + IIS requires ~1.8–2.2 GB RAM. During MySQL Server installation, select the *Development Computer* profile and cap `innodb_buffer_pool_size` to **512 MB – 1 GB** in `my.ini` to prevent memory contention.
* **File Upload/Download Storage & IIS Limits:** Uploaded files will be stored in an isolated directory outside the web root (e.g., `C:\AppStorage\Uploads`) so application updates never overwrite user documents. IIS `maxAllowedContentLength` will be configured to support larger document/image uploads.
* **Disk Hygiene & Automated Backups:** Disabling Windows hibernation (`powercfg -h off`) immediately frees ~2–3 GB of SSD space. Rather than paying extra for add-on backup storage initially, a scheduled Windows Task will run daily `mysqldump` and folder backups synced to cloud storage (Google Drive / OneDrive / S3).

---

> **Checkout Reminder:** At TezHost checkout, ensure the Operating System dropdown is set to **Windows Server** (not Linux/cPanel) and currency is switched to **Rs PKR**.
