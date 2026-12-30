using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Data;
using Application.DTO;
using Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
namespace Infrastructure.Repositories

{
    public class CollateralRepository : ICollateral
    {
       
     private readonly IDbContextFactory<ApplicationDbContext> _contextFactory;
     private readonly IUserContext _userContext;

    public CollateralRepository(IDbContextFactory<ApplicationDbContext> contextFactory, IUserContext userContext)
        {
        //    dbContext=context; 
        _contextFactory = contextFactory;
        _userContext = userContext;
        }
    
        public async Task<List<Collateral>> GetAllCollateralsAsync()
        {
            using var dbContext = await _contextFactory.CreateDbContextAsync();
            if (_userContext.Id == null)
            {
                return new List<Collateral>();
            }
            return await dbContext.Collaterals
                .AsNoTracking()
                .Include(a => a.LoanApplication)
                .Where(a => a.PersonId == _userContext.PersonId)
                .OrderByDescending(x => x.Id).ToListAsync();
        }
        public async Task<Collateral?> GetCollateralByIdAsync(int Id)
        {
            using var dbContext = await _contextFactory.CreateDbContextAsync();
            if (_userContext.Id == null)
            {
                return null;
            }
            return await dbContext.Collaterals
                .AsNoTracking()
                .Where(a => a.PersonId == _userContext.PersonId) 
                .FirstOrDefaultAsync(t => t.Id == Id);
        }
         public async Task CreateCollateralAsync(CollateralCreateDTO collateralDTO)
        {

         if (_userContext.Id == null)
            {
                throw new Exception("User not authenticated");
            }

            var problem = CollateralRules.Validate(collateralDTO);
            if (problem != null)
            {
                throw new InvalidOperationException(problem);
            }

            using var dbContext = await _contextFactory.CreateDbContextAsync();

    // 2. Query 'Users' from the dbContext instance, NOT the factory
         var user = await dbContext.Users
        .Include(u => u.Person) // You'll likely need this to link the account
        .FirstOrDefaultAsync(u => u.Id == _userContext.Id);

            if (user == null)
            {
                throw new Exception("User record not found");
            }

            if (user.Person == null)
            {
                throw new Exception("Authenticated user does not have an associated Person record.");
            }
          
            var loanApplication = await dbContext.LoanApplications.FindAsync(collateralDTO.LoanApplicationId)
                ?? throw new InvalidOperationException("Please select a valid Loan Application.");
            var hasLocation = CollateralRules.RequiresLocation(collateralDTO.AssetType);
            var _collateral = new Collateral
            {
                AssetName = collateralDTO.AssetName,
                AssetType = collateralDTO.AssetType,
                LoanApplication = loanApplication,
                PersonId = user.Person.Id,
                Province = hasLocation ? collateralDTO.Province : null,
                District = hasLocation ? collateralDTO.District : null,
                Sector = hasLocation ? collateralDTO.Sector : null,
                Cell = hasLocation ? collateralDTO.Cell : null,
                Village = hasLocation ? collateralDTO.Village : null,
                EstimatedValue = collateralDTO.EstimatedValue,
                IdentificationNumber = collateralDTO.IdentificationNumber,
                Description = collateralDTO.Description,
                ValuerName = collateralDTO.ValuerName,
                ValuationDate = collateralDTO.ValuationDate.GetValueOrDefault(DateTime.Now),
                
              
            };
            dbContext.Collaterals.Add(_collateral);

            // Saved in the same transaction as the collateral, and listed under the loan's supporting documents.
            void AddDocument(string? name, byte[]? file)
            {
                if (name == null || file == null) return;
                dbContext.ProvidedDocuments.Add(new ProvidedDocument
                {
                    DocumentName = string.IsNullOrWhiteSpace(_collateral.AssetName) ? name : $"{name} - {_collateral.AssetName}",
                    DocumentFile = file,
                    LoanApplication = loanApplication,
                    PersonId = user.Person.Id,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = _userContext.FullName
                });
            }
            AddDocument(CollateralRules.OwnershipDocumentName(collateralDTO.AssetType), collateralDTO.OwnershipDocument);
            AddDocument(CollateralRules.AssetImageName, collateralDTO.AssetImage);
            AddDocument(CollateralRules.ValuationDocumentName, collateralDTO.ValuationDocument);

            dbContext.ActivityLogs.Add(ActivityLogFactory.Create(
                _userContext,
                "Collateral Added",
                nameof(Collateral),
                _collateral.IdentificationNumber ?? _collateral.Id.ToString(),
                $"Added collateral {_collateral.AssetName} (Type: {_collateral.AssetType}, Value: {_collateral.EstimatedValue:N2}) for loan application {loanApplication?.ApplicationCode}."
            ));
            dbContext.SaveChanges();
        }
        public async Task UpdateCollateralAsync(int Id, CollateralUpdateDTO collateralDTO)
        {
            using var dbContext = await _contextFactory.CreateDbContextAsync();
            var _collateral = await dbContext.Collaterals
                .Include(c => c.LoanApplication)
                .FirstOrDefaultAsync(c => c.Id == Id);
    
            if (_collateral != null)
            {
                var hasLocation = CollateralRules.RequiresLocation(collateralDTO.AssetType);
                var oldAssetName = _collateral.AssetName;
                var oldEstimatedValue = _collateral.EstimatedValue;

                _collateral.AssetName = collateralDTO.AssetName;
                _collateral.AssetType = collateralDTO.AssetType;
                _collateral.Province = hasLocation ? collateralDTO.Province : null;
                _collateral.District = hasLocation ? collateralDTO.District : null;
                _collateral.Sector = hasLocation ? collateralDTO.Sector : null;
                _collateral.Cell = hasLocation ? collateralDTO.Cell : null;
                _collateral.Village = hasLocation ? collateralDTO.Village : null;
                _collateral.EstimatedValue = collateralDTO.EstimatedValue;
                _collateral.IdentificationNumber = collateralDTO.IdentificationNumber;
                _collateral.Description = collateralDTO.Description;
                _collateral.ValuerName = collateralDTO.ValuerName;
                _collateral.ValuationDate = collateralDTO.ValuationDate ?? _collateral.ValuationDate;

                dbContext.ActivityLogs.Add(ActivityLogFactory.Create(
                    _userContext,
                    "Collateral Edited",
                    nameof(Collateral),
                    _collateral.IdentificationNumber ?? _collateral.Id.ToString(),
                    $"Edited collateral {_collateral.AssetName}. Name: {oldAssetName} -> {_collateral.AssetName}, Value: {oldEstimatedValue:N2} -> {_collateral.EstimatedValue:N2}."
                ));

                dbContext.SaveChanges();
            }
        }

        public async Task DeleteCollateralAsync(int id)
        {
            using var dbContext = await _contextFactory.CreateDbContextAsync();
            var collateral = await dbContext.Collaterals
                .Include(c => c.LoanApplication)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (collateral == null)
            {
                throw new KeyNotFoundException("Collateral not found.");
            }

            dbContext.Collaterals.Remove(collateral);
            dbContext.ActivityLogs.Add(ActivityLogFactory.Create(
                _userContext,
                "Collateral Deleted",
                nameof(Collateral),
                collateral.IdentificationNumber ?? collateral.Id.ToString(),
                $"Deleted collateral {collateral.AssetName} (Type: {collateral.AssetType}, Value: {collateral.EstimatedValue:N2}) associated with loan {collateral.LoanApplication?.ApplicationCode}."
            ));

            await dbContext.SaveChangesAsync();
        }
    }
}   
    
    
        
