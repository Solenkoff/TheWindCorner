document.addEventListener("DOMContentLoaded", function () {

    initializeImageUploader();

    const categorySelect = document.getElementById("Category");
    const itemTypeSelect = document.getElementById("ItemType");
    const mappingElement = document.getElementById("category-item-types");

    if (!categorySelect || !itemTypeSelect || !mappingElement) {
        return;
    }

    const categoryItemTypes = JSON.parse(mappingElement.textContent);

    function populateItemTypes(selectedItemType = "") {
        const category = categorySelect.value;
        const itemTypes = categoryItemTypes[category] || [];

        itemTypeSelect.replaceChildren(
            new Option("Select item type", "")
        );

        itemTypes.forEach(function (itemType) {
            itemTypeSelect.add(new Option(itemType, itemType));
        });

        itemTypeSelect.disabled = itemTypes.length === 0;
        itemTypeSelect.value = itemTypes.includes(selectedItemType)
            ? selectedItemType
            : "";

    }

    categorySelect.addEventListener("change", function () {
        populateItemTypes();
    });

    
    populateItemTypes(itemTypeSelect.dataset.selectedValue);

    function initializeImageUploader() {
        const uploader = document.getElementById("image-uploader");
        const fileInput = document.getElementById("Images");
        const previewContainer = document.getElementById("image-preview-container");
        const errorContainer = document.getElementById("image-upload-error");

        if (!uploader || !fileInput || !previewContainer || !errorContainer) {
            return;
        }

        const maxCount = Number(uploader.dataset.maxCount);
        const maxSize = Number(uploader.dataset.maxSize);
        const allowedExtensions = uploader.dataset.allowedExtensions
            .split(",")
            .map(extension => extension.toLowerCase());

        const existingImagesElement = document.getElementById("existing-images");

        const orderInputs = document.getElementById("image-order-inputs");

        const existingImages = existingImagesElement
            ? JSON.parse(existingImagesElement.textContent)
            : [];

        let selectedImages = existingImages.map(image => ({
            id: image.id,
            path: image.path,
            file: null
        }));

        function validateFile(file) {
            const extension = file.name
                .substring(file.name.lastIndexOf("."))
                .toLowerCase();

            if (!allowedExtensions.includes(extension)) {
                return `${file.name}: Unsupported image format.`;
            }

            if (file.size === 0) {
                return `${file.name}: The file is empty.`;
            }

            if (file.size > maxSize) {
                return `${file.name}: Maximum file size is ${maxSize / (1024 * 1024)
                    } MB.`;
            }

            return null;
        }

        function synchronizeFileInput() {
            const dataTransfer = new DataTransfer();

            orderInputs.replaceChildren();

            function addHiddenInput(name, value) {
                const input = document.createElement("input");

                input.type = "hidden";
                input.name = name;
                input.value = value;

                orderInputs.appendChild(input);
            }

            let newImageIndex = 0;

            selectedImages.forEach(image => {
                if (image.file) {
                    dataTransfer.items.add(image.file);

                    addHiddenInput(
                        "ImageOrder",
                        `new:${newImageIndex}`
                    );

                    newImageIndex++;
                } else {
                    addHiddenInput(
                        "ExistingImageIds",
                        image.id
                    );

                    addHiddenInput(
                        "ImageOrder",
                        `existing:${image.id}`
                    );
                }
            });

            fileInput.files = dataTransfer.files;
        }

        function renderPreviews() {
            // cleean old image URLs.
            previewContainer.querySelectorAll("img").forEach(image => {
                if (image.src.startsWith("blob:")) {
                    URL.revokeObjectURL(image.src);
                }
            });

            previewContainer.replaceChildren();

            for (let i = 0; i < maxCount; i++) {
                const slot = document.createElement("div");
                slot.className = "item-image-slot";

                if (i === 0) {
                    slot.classList.add("main-image-slot");
                }

                if (i < selectedImages.length) {
                    const selectedImage = selectedImages[i];

                    const image = document.createElement("img");

                    image.src = selectedImage.file
                        ? URL.createObjectURL(selectedImage.file)
                        : selectedImage.path;

                    image.alt = selectedImage.file
                        ? selectedImage.file.name
                        : "Equipment photo";

                    image.className = "item-image-preview";

                    slot.appendChild(image);

                    
                    const removeButton = document.createElement("button");
                    removeButton.type = "button";
                    removeButton.className = "item-image-remove";
                    removeButton.innerHTML = '<i class="bi bi-x-lg"></i>';
                    removeButton.title = "Remove photo";
                    removeButton.setAttribute("aria-label", "Remove photo");

                    removeButton.addEventListener("click", function () {
                        selectedImages.splice(i, 1);

                        errorContainer.textContent = "";

                        synchronizeFileInput();
                        renderPreviews();
                    });

                    slot.appendChild(removeButton);

                    if (i === 0) {
                        const mainLabel = document.createElement("span");
                        mainLabel.className = "item-image-main-label";
                        mainLabel.textContent = "Main photo";

                        slot.appendChild(mainLabel);
                    } else {
                        const mainButton = document.createElement("button");
                        mainButton.type = "button";
                        mainButton.className = "item-image-set-main";
                        mainButton.textContent = "Set as main";

                        mainButton.addEventListener("click", function () {
                            const [selectedImage] = selectedImages.splice(i, 1);
                            selectedImages.unshift(selectedImage);

                            synchronizeFileInput();
                            renderPreviews();
                        });

                        slot.appendChild(mainButton);
                    }

                } else {

                    const addButton = document.createElement("button");
                    addButton.type = "button";
                    addButton.className = "item-image-add";

                    addButton.innerHTML = `
                    <i class="bi bi-camera"></i>
                    <span>${i === 0 ? "Main photo" : "Add photo"}</span>
                    `;

                    addButton.addEventListener("click", function () {
                        fileInput.click();
                    });

                    slot.appendChild(addButton);
                }

                previewContainer.appendChild(slot);
            }

        }

        fileInput.addEventListener("change", function () {
            const newFiles = Array.from(fileInput.files);
            const errors = [];

            for (const file of newFiles) {
                if (selectedImages.length >= maxCount) {
                    errors.push(`You can add up to ${maxCount} photos.`);
                    break;
                }

                const validationError = validateFile(file);

                if (validationError) {
                    errors.push(validationError);
                    continue;
                }

                selectedImages.push({
                    id: null,
                    path: null,
                    file: file
                });
            }

            errorContainer.textContent = errors.join(" ");

            synchronizeFileInput();
            renderPreviews();
        });

        synchronizeFileInput();
        renderPreviews();

    }

});