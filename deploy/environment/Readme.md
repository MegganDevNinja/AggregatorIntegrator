# Local Debug instructions
`az login`
Then 
`az account set --subscription 'HS Dev/Test' `
Then 
`az deployment group create --resource-group rg-burgerking-dev --template-file .\Infrastructure.bicep`