# Utilities Project - Menu Generation System

This project contains the core utilities for generating and managing menus across multiple third-party delivery platforms (UberEats, Mr D Food, etc.).

## Architecture Overview

The menu generation system follows a modular, strategy-based architecture that allows for platform-specific customization while maintaining a common core.

### Diagrams

- **[Process Flow Diagram](ProcessFlowDiagram.mmd)** - Complete workflow from menu detail processing to platform upload
- **[Class Diagram](ClassDiagram.mmd)** - Class structure, interfaces, and relationships

## Key Components

### 1. Menu Generators

The system provides platform-specific menu generators:

#### **TransactionServicesMenuGenerator**
- Generates menus for the **UberEats** platform
- Handles UberEats-specific JSON structure and requirements
- Configures 24-hour store menus with time-based availability
- Processes menu variations (Halaal, Classic, No Shakes, etc.)
- Key Methods:
  - `CreateUberEatsMenu()` - Main entry point for menu generation
  - `ProcessMenuDetailAsync()` - Processes specific menu configurations
  - `PopulateUberEatsMenu()` - Creates platform-specific menu structure
  - `UploadUberMenu()` - Uploads menu to UberEats API

#### **TransactionServicesMrDMenuGenerator**
- Generates menus for the **Mr D Food** platform
- Handles Mr D-specific JSON structure and requirements
- Similar architecture to UberEats generator but with platform-specific implementations

### 2. Base Infrastructure

#### **TSMenuBase** (Abstract Base Class)
Provides common functionality for all menu generators:
- Menu retrieval from Transaction Services
- Menu type configuration (Halaal, Classic, etc.)
- Store-specific feature flags (No Shakes, PET bottles)
- Menu section filtering and organization

#### **TSMenuBuilder**
Implements `ITSMenuBuilder` interface:
- Builds the base Transaction Services menu
- Retrieves menu data from the PoS (Point of Sale) system
- Configures menu items and sections

#### **MenuGeneratorBuilder**
Implements `IMenuGeneratorBuilder` interface:
- Configures platform-specific menu features:
  - **Espresso Beverages** - Adds coffee/beverage customizations
  - **Promos** - Integrates promotional items
  - **24-Hour Stores** - Sets up time-based menu availability

### 3. Strategy Pattern for Variants

The system uses the **Strategy Pattern** to handle different meal variant types dynamically.

#### **IVariantStrategyFactory**
Factory for creating variant strategies based on meal type.

#### **Variant Creation Strategies**

**Single Variant Strategies** (`ISingleVariantCreationStrategy`):
- **AlaCarteVariantStrategy** - Creates a la carte (standalone item) variants
- **MediumVariantStrategy** - Creates medium meal combo variants
- **LargeVariantStrategy** - Creates large meal combo variants
- **StandaloneVariantStrategy** - Creates standalone product variants

**Multiple Variant Strategies** (`IVariantListCreationStrategy`):
- **GroupedMealsStrategy** - Creates variants for grouped meal items (e.g., family meals)
- **OutlierItemsStrategy** - Handles special case items that don't fit standard patterns

Each strategy:
- Determines appropriate variant configuration
- Calculates pricing based on meal components
- Creates modifier groups for customization options
- Builds platform-specific variant structures

### 4. Platform-Specific Builders

#### **UberVariantBuilder** (`IUberVariantBuilder`)
Builds UberEats-specific variant structures:
- Creates `UberEatsVariant` objects
- Builds modifier groups for customizations (drinks, sides, etc.)
- Generates modifier items with pricing
- Formats data according to UberEats API requirements

#### **MrDVariantBuilder** (`IMrDVariantBuilder`)
Builds Mr D Food-specific variant structures:
- Creates `MrDVariant` objects
- Builds modifier groups using Mr D's structure
- Generates products with Mr D-specific formatting

### 5. Key Features

#### Menu Variation Support
- **Halaal Menus** - Excludes non-Halaal items
- **Classic Menus** - Standard full menu
- **No Shakes Stores** - Removes shake items for stores without shake machines
- **PET Bottle Stores** - Adjusts drink options for stores with bottled beverages
- **Full Menu Stores** - All items available all day
- **24-Hour Stores** - Dynamic menu scheduling with time-based item availability

#### Store Configuration
Each store can have:
- Custom menu type (Halaal, Classic, etc.)
- Operating hours for non-24-hour stores
- Feature flags (No Shakes, PET bottles, etc.)
- Store-specific availability schedules

#### Parallel Processing
- Uses `SemaphoreSlim` to control concurrent uploads (max 10 concurrent requests)
- Prevents API overload while optimizing upload performance
- Parallel processing for multiple stores

#### Menu Caching
- Caches generated menus by menu type
- Reduces duplicate menu generation
- Improves performance when uploading to multiple stores with same menu type

#### Dynamic Pricing
- Calculates prices based on meal components
- Handles promotional pricing
- Supports combo meal pricing with default items
- Calculates variant price differences

## Workflow

1. **Process Menu Detail** - Parse menu configuration (menu type, store ID, features)
2. **Build TS Menu** - Retrieve and build base menu from Transaction Services
3. **Configure Platform Specifics** - Apply platform-specific configurations
4. **Get Menu Sections** - Filter and organize menu sections
5. **Loop Through Items** - Process each menu item
6. **Create Variants** - Use strategy factory to create appropriate variants
7. **Build Platform Structure** - Format data for target platform
8. **Upload** - Send menu to platform API

## Dependencies

- **TransactionService** - PoS menu data provider
- **UberService** / **MrDService** - Platform API clients
- **Repository** - Database access for store configuration
- **IFeatureManager** - Feature flag management
- **MenuGenerationSettings** - Configuration settings

## Configuration

Menu generation is configured via `appsettings.json`:
- Menu types and variations
- Store-specific settings
- Time-based availability rules
- Promotional item configuration
- Platform-specific settings

## Usage Example

```csharp
// UberEats Menu Generation
var menuGenerator = serviceProvider.GetService<TransactionServicesMenuGenerator>();
var menuResponses = await menuGenerator.CreateUberEatsMenu();

// Mr D Menu Generation
var mrDGenerator = serviceProvider.GetService<TransactionServicesMrDMenuGenerator>();
var mrDResponses = await mrDGenerator.CreateMrDMenu();
```

## Error Handling

- Validates menu data before upload
- Logs errors and warnings
- Returns detailed response models with success/error information
- Continues processing remaining stores on individual failures

## Testing

See `AggregatorIntegrator.Tests` project for unit tests covering (TO-DO):
- Menu generation logic
- Variant creation strategies
- Platform-specific formatting
- Store configuration scenarios
