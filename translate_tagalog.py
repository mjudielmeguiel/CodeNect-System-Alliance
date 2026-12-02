import os, re, json, shutil

# Translation map: exact Tagalog string (inside quotes) -> English
# Keys are the exact content between double quotes in the VB source
translations = {
    # === ADMIN\Branch\Branch Manage.vb ===
    "✅ Naidagdag at NAI-SAVE na!": "✅ Added and SAVED!",

    # === ADMIN\Branch\Select Branch.vb ===
    "Paalala": "Notice",
    "❌ Buksan muna ang **Add New Branch** form bago pumili ng branch.": "❌ Open the **Add New Branch** form first before selecting a branch.",

    # === ADMIN\Branch\frmBranch_Information.vb ===
    "✅ PDF Naigawa na!": "✅ PDF Generated!",

    # === ADMIN\Product Management ADMIN\ADD_Description.vb ===
    "Ang Barcode o SKU na iyong inilagay ay nakarehistro na para sa Branch at Account na ito.": "The Barcode or SKU you entered is already registered for this Branch and Account.",
    "Hindi maaaring magkaroon ng dalawang magkatulad na talaan.": "Cannot have two identical records.",
    "Hindi mabuksan ang litrato: ": "Cannot open the image: ",
    "I-save ang produkto?{Environment.NewLine}Account ID: {Current_AccountID}{Environment.NewLine}Branch ID: {Current_BranchID}{Environment.NewLine}SKU: {txtSKU.Text}": "Save the product?{Environment.NewLine}Account ID: {Current_AccountID}{Environment.NewLine}Branch ID: {Current_BranchID}{Environment.NewLine}SKU: {txtSKU.Text}",
    "Ilagay ang Barcode.": "Please enter the Barcode.",
    "Ilagay ang Deskripsyon.": "Please enter the Description.",
    "Ilagay ang dami ng Stock.": "Please enter the Stock quantity.",
    "Info mula sa vendor: ": "Info from vendor: ",
    "Kailangan": "Required",
    "Kumpirmahin": "Confirm",
    "Mga Larawan|*.jpg;*.jpeg;*.png;*.bmp;*.gif": "Images|*.jpg;*.jpeg;*.png;*.bmp;*.gif",
    "Paalala: Mayroon na": "Notice: Already exists",
    "Pangalan ng Branch: {BranchNameFromDashboard}{Environment.NewLine}": "Branch Name: {BranchNameFromDashboard}{Environment.NewLine}",
    "Pumili ng Litrato ng Produkto": "Select Product Image",
    "Tagumpay": "Success",
    "Tingnan kung pareho ang baybay nito sa table na User_Accounts.": "Check if it is spelled the same in the User_Accounts table.",
    "Walang Natagpuan": "Not Found",
    "⚠️ Hindi makita ang impormasyon para sa Branch: [{BranchNameFromDashboard}]{Environment.NewLine}": "⚠️ Cannot find information for Branch: [{BranchNameFromDashboard}]{Environment.NewLine}",
    "⚠️ MAYROON NANG KAPAREHONG PRODUKTO SA DATABASE!": "⚠️ A DUPLICATE PRODUCT ALREADY EXISTS IN THE DATABASE!",
    "✅ Matagumpay na nakuha ang mga ID!{Environment.NewLine}": "✅ Successfully retrieved the IDs!{Environment.NewLine}",
    "✅ Na-save nang matagumpay!{Environment.NewLine}Account ID: {Current_AccountID}{Environment.NewLine}Branch ID: {Current_BranchID}": "✅ Saved successfully!{Environment.NewLine}Account ID: {Current_AccountID}{Environment.NewLine}Branch ID: {Current_BranchID}",
    "❌ Error habang kinukuha ang ID:": "❌ Error while retrieving the ID:",
    "❌ Error habang tinitingnan kung may kapareho: ": "❌ Error while checking for duplicates: ",
    "❌ Hindi na-save: ": "❌ Not saved: ",
    "❌ Walang nakuhang Account o Branch ID. Hindi makakapag-save.": "❌ No Account or Branch ID retrieved. Cannot save.",
    "❌ Walang nakuhang pangalan ng Branch mula sa Dashboard.": "❌ No Branch name retrieved from the Dashboard.",

    # === ADMIN\Product Management ADMIN\frmCategory.vb ===
    "Burahin ba ang: ": "Delete: ",
    "Ilagay ang pangalan ng Category.": "Please enter the Category name.",
    "May ganito nang Category.": "This Category already exists.",
    "Nabura na ang Category.": "Category deleted.",
    "Naidagdag na ang Category.": "Category added.",
    "Pumili muna ng buburahin sa listahan.": "Please select an item to delete from the list first.",

    # === ADMIN\Sales Report\frmDailySalesSummary.vb ===
    "Hindi mabasa ang petsa.": "Cannot read the date.",
    "Hindi mabuksan: {ex.Message}": "Cannot open: {ex.Message}",

    # === CASHIER\frmCash_Deposit.vb ===
    "Cash Deposit naitala nang matagumpay! 🎉": "Cash Deposit recorded successfully! 🎉",
    "Error habang nagse-save: ": "Error while saving: ",
    "Ilagay ang buong pangalan.": "Please enter the full name.",
    "Ilagay ang tamang halaga na mas mataas sa 0.": "Please enter a valid amount greater than 0.",
    "Kinakailangan": "Required",
    "Maling Halaga": "Invalid Amount",

    # === CASHIER\frmOnlinePayment.vb ===
    "Maaaring magbayad hanggang ₱{RemainingBalance:N2} lang.": "You can only pay up to ₱{RemainingBalance:N2}.",
    "Maglagay ng tamang halaga na mas mataas sa 0.": "Please enter a valid amount greater than 0.",
    "Pumili muna ng paraan ng pagbabayad.": "Please select a payment method first.",

    # === CASHIER\frmPWDDiscount.vb ===
    "Pumili muna ng Discount Type.": "Please select a Discount Type first.",

    # === INV\frmPcount.vb ===
    "Hindi Nakita": "Not Found",
    "Nai-save": "Saved",
    "Nai-save na!{vbCrLf}Transaction ID: {currentTransID}{vbCrLf}{vbCrLf}✅ Awtomatikong na-update na ang Stock Quantity!": "Saved!{vbCrLf}Transaction ID: {currentTransID}{vbCrLf}{vbCrLf}✅ Stock Quantity automatically updated!",
    "Produkto HINDI nakita!{vbCrLf}{vbCrLf}Hinanap: [{searchValue}]{vbCrLf}ACCOUNT_ID: {userAccountID}{vbCrLf}BRANCH_ID: {userBranchID}": "Product NOT found!{vbCrLf}{vbCrLf}Searched: [{searchValue}]{vbCrLf}ACCOUNT_ID: {userAccountID}{vbCrLf}BRANCH_ID: {userBranchID}",
    "Wala pang produkto na inilagay.": "No products entered yet.",
    "Walang Laman": "Empty",

    # === Stock IN OUT\PO\History.vb ===
    "Walang datos na ma-i-save.": "No data to save.",

    # === Stock IN OUT\PO\PO Logs\Order_History.vb ===
    "Walang nakitang RECEIVED o CANCELLED na transaction sa napiling petsa.": "No RECEIVED or CANCELLED transactions found on the selected date.",

    # === Stock IN OUT\PO\PO Logs\frmTransaction_Items.vb ===
    "Walang nakitang produkto para sa PO: {SelectedPONumber}": "No products found for PO: {SelectedPONumber}",
    "Walang natanggap na PO Number!": "No PO Number received!",

    # === Stock IN OUT\STR\frmStock_Transfer.vb ===
    "Walang laman ang Account ID! Siguraduhin na naiset ito sa Login.": "Account ID is empty! Make sure it is set at Login.",

    # === VENDOR\Dashboard Panel Forms\frmOrderDetails.vb ===
    "I-saave ang binago at markahan as ORDER PLACED?": "Save changes and mark as ORDER PLACED?",
    "Ilagay lang ang numero na 0 o mas mataas!": "Please enter a number of 0 or higher!",
    "Maling numero! Ilagay lamang ang dami.": "Invalid number! Please enter the quantity only.",
    "✅ NA-SAVE! Kabuuang babayaran: {grandTotalAll:N2}": "✅ SAVED! Total amount due: {grandTotalAll:N2}",
}

# Also handle case variations - some strings may have different casing
# Add lowercase variants where needed
extra_translations = {}
for tag, eng in translations.items():
    # If the tag starts with uppercase but might appear lowercase
    lower_tag = tag[0].lower() + tag[1:] if tag else tag
    if lower_tag != tag and lower_tag not in translations:
        lower_eng = eng[0].lower() + eng[1:] if eng else eng
        extra_translations[lower_tag] = lower_eng
translations.update(extra_translations)

# Files to process (only .vb files, skip Designer.vb since they're English)
skip_dirs = {'bin', 'obj', 'packages', '.git', '.freebuff', 'Supabase'}
modified_files = []
replacement_count = 0

for root, dirs, files in os.walk('.'):
    dirs[:] = [d for d in dirs if d not in skip_dirs]
    for f in files:
        if not f.endswith('.vb') or f.endswith('.Designer.vb'):
            continue
        path = os.path.join(root, f)
        try:
            with open(path, 'r', encoding='utf-8', errors='ignore') as fh:
                content = fh.read()
        except Exception:
            continue

        original = content
        file_replacements = 0

        # Replace exact quoted strings: "tag" -> "eng"
        for tag, eng in translations.items():
            old = '"' + tag + '"'
            new = '"' + eng + '"'
            if old in content:
                count = content.count(old)
                content = content.replace(old, new)
                file_replacements += count

        # Also handle interpolated strings with $ prefix: $"tag" -> $"eng"
        for tag, eng in translations.items():
            old = '$"' + tag + '"'
            new = '$"' + eng + '"'
            if old in content:
                count = content.count(old)
                content = content.replace(old, new)
                file_replacements += count

        if file_replacements > 0:
            # Backup original
            backup_path = path + '.tagalog_backup'
            if not os.path.exists(backup_path):
                shutil.copy2(path, backup_path)
            with open(path, 'w', encoding='utf-8') as fh:
                fh.write(content)
            modified_files.append((path, file_replacements))
            replacement_count += file_replacements

print(f"Modified {len(modified_files)} files, {replacement_count} total replacements")
for path, count in modified_files:
    print(f"  {path}: {count} replacements")

# Save report
with open('translation_report.txt', 'w', encoding='utf-8') as f:
    f.write(f"Modified {len(modified_files)} files, {replacement_count} total replacements\n\n")
    for path, count in modified_files:
        f.write(f"  {path}: {count} replacements\n")
    f.write("\n\n=== Translation Map ===\n")
    for tag, eng in sorted(translations.items()):
        f.write(f"  {tag!r} -> {eng!r}\n")
