-- Users tábla
CREATE TABLE Users (
    user_id INT AUTO_INCREMENT PRIMARY KEY,
    username VARCHAR(50) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    role ENUM('admin', 'specialist', 'warehouse_manager', 'warehouse_worker') NOT NULL,
    full_name VARCHAR(100) NOT NULL,
    email VARCHAR(100),
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Categories tábla
CREATE TABLE Categories (
    category_id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    description TEXT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Components tábla
CREATE TABLE Components (
    component_id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    category_id INT,
    unit_price DECIMAL(10,2) NOT NULL,
    max_per_shelf INT NOT NULL,
    CONSTRAINT fk_components_category FOREIGN KEY (category_id) REFERENCES Categories(category_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Shelves tábla
CREATE TABLE Shelves (
    shelf_id INT AUTO_INCREMENT PRIMARY KEY,
    shelf_code VARCHAR(20) NOT NULL UNIQUE,
    row_no INT NOT NULL,
    col_no INT NOT NULL,
    level_no INT NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Inventory tábla
CREATE TABLE Inventory (
    inventory_id INT AUTO_INCREMENT PRIMARY KEY,
    component_id INT NOT NULL,
    shelf_id INT NOT NULL,
    quantity INT NOT NULL,
    UNIQUE KEY uq_component_shelf (component_id, shelf_id),
    CONSTRAINT fk_inventory_component FOREIGN KEY (component_id) REFERENCES Components(component_id),
    CONSTRAINT fk_inventory_shelf FOREIGN KEY (shelf_id) REFERENCES Shelves(shelf_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Customers tábla
CREATE TABLE Customers (
    customer_id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    email VARCHAR(100),
    phone VARCHAR(20),
    address TEXT,
    created_by INT,
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_customers_user FOREIGN KEY (created_by) REFERENCES Users(user_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Projects tábla
CREATE TABLE Projects (
    project_id INT AUTO_INCREMENT PRIMARY KEY,
    customer_id INT NOT NULL,
    specialist_id INT NOT NULL,
    location VARCHAR(255) NOT NULL,
    description TEXT,
    status ENUM('New', 'Draft', 'Wait', 'Scheduled', 'InProgress', 'Completed', 'Failed') DEFAULT 'New',
    estimated_hours DECIMAL(5,2),
    total_cost DECIMAL(10,2),
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_projects_customer FOREIGN KEY (customer_id) REFERENCES Customers(customer_id),
    CONSTRAINT fk_projects_specialist FOREIGN KEY (specialist_id) REFERENCES Users(user_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ProjectComponents tábla
CREATE TABLE ProjectComponents (
    project_component_id INT AUTO_INCREMENT PRIMARY KEY,
    project_id INT NOT NULL,
    component_id INT NOT NULL,
    quantity_needed INT NOT NULL,
    status ENUM('pending', 'reserved', 'released') DEFAULT 'pending',
    CONSTRAINT fk_project_components_project FOREIGN KEY (project_id) REFERENCES Projects(project_id),
    CONSTRAINT fk_project_components_component FOREIGN KEY (component_id) REFERENCES Components(component_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Purchases tábla
CREATE TABLE Purchases (
    purchase_id INT AUTO_INCREMENT PRIMARY KEY,
    component_id INT NOT NULL,
    quantity_ordered INT NOT NULL,
    unit_price DECIMAL(10,2),
    ordered_by INT,
    ordered_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    received_at DATETIME NULL,
    CONSTRAINT fk_purchases_component FOREIGN KEY (component_id) REFERENCES Components(component_id),
    CONSTRAINT fk_purchases_user FOREIGN KEY (ordered_by) REFERENCES Users(user_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Project státusz napló
CREATE TABLE ProjectStatusLog (
    log_id INT AUTO_INCREMENT PRIMARY KEY,
    project_id INT NOT NULL,
    status VARCHAR(20) NOT NULL,
    changed_by INT,
    changed_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    notes TEXT,
    CONSTRAINT fk_statuslog_project FOREIGN KEY (project_id) REFERENCES Projects(project_id),
    CONSTRAINT fk_statuslog_user FOREIGN KEY (changed_by) REFERENCES Users(user_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ReservedComponents tábla
CREATE TABLE ReservedComponents (
    reservation_id INT AUTO_INCREMENT PRIMARY KEY,
    project_component_id INT NOT NULL,
    inventory_id INT NOT NULL,
    quantity_reserved INT NOT NULL,
    reserved_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    released_at DATETIME NULL,
    CONSTRAINT fk_reserved_project_component FOREIGN KEY (project_component_id) REFERENCES ProjectComponents(project_component_id),
    CONSTRAINT fk_reserved_inventory FOREIGN KEY (inventory_id) REFERENCES Inventory(inventory_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Raktár polcok alapadatai
INSERT INTO Shelves (shelf_code, row_no, col_no, level_no) VALUES
('1-1-1', 1, 1, 1), ('1-1-2', 1, 1, 2), ('1-1-3', 1, 1, 3), ('1-1-4', 1, 1, 4), ('1-1-5', 1, 1, 5), ('1-1-6', 1, 1, 6),
('1-2-1', 1, 2, 1), ('1-2-2', 1, 2, 2), ('1-2-3', 1, 2, 3), ('1-2-4', 1, 2, 4), ('1-2-5', 1, 2, 5), ('1-2-6', 1, 2, 6),
('2-1-1', 2, 1, 1), ('2-1-2', 2, 1, 2), ('2-1-3', 2, 1, 3), ('2-1-4', 2, 1, 4), ('2-1-5', 2, 1, 5), ('2-1-6', 2, 1, 6),
('2-2-1', 2, 2, 1), ('2-2-2', 2, 2, 2), ('2-2-3', 2, 2, 3), ('2-2-4', 2, 2, 4), ('2-2-5', 2, 2, 5), ('2-2-6', 2, 2, 6);