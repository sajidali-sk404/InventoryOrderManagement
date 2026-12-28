using InventoryOrderManagement.Core.DTOs.Customers;
using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Exceptions;
using InventoryOrderManagement.Core.Interfaces.Repositories;
using InventoryOrderManagement.Core.Interfaces.Services;

namespace InventoryOrderManagement.Core.Services;

public sealed class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;

    public CustomerService(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<IReadOnlyList<CustomerDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var customers = await _customerRepository.ListAsync(cancellationToken);
        return customers.OrderBy(customer => customer.FullName).Select(MapToDto).ToList();
    }

    public async Task<CustomerDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await GetCustomerOrThrowAsync(id, cancellationToken);
        return MapToDto(customer);
    }

    public async Task<CustomerDto> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);

        if (await _customerRepository.EmailExistsAsync(email, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"A customer with email '{email}' already exists.");
        }

        var customer = new Customer
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = NormalizeOptional(request.Phone),
            Address = NormalizeOptional(request.Address)
        };

        await _customerRepository.AddAsync(customer, cancellationToken);
        await _customerRepository.SaveChangesAsync(cancellationToken);

        return MapToDto(customer);
    }

    public async Task<CustomerDto> UpdateAsync(
        int id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var customer = await GetCustomerOrThrowAsync(id, cancellationToken);
        var email = NormalizeEmail(request.Email);

        if (await _customerRepository.EmailExistsAsync(email, id, cancellationToken))
        {
            throw new ConflictException($"A customer with email '{email}' already exists.");
        }

        customer.FullName = request.FullName.Trim();
        customer.Email = email;
        customer.Phone = NormalizeOptional(request.Phone);
        customer.Address = NormalizeOptional(request.Address);

        _customerRepository.Update(customer);
        await _customerRepository.SaveChangesAsync(cancellationToken);

        return MapToDto(customer);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await GetCustomerOrThrowAsync(id, cancellationToken);

        if (await _customerRepository.HasOrdersAsync(id, cancellationToken))
        {
            throw new ConflictException("Customer cannot be deleted because they have existing orders.");
        }

        _customerRepository.Remove(customer);
        await _customerRepository.SaveChangesAsync(cancellationToken);
    }

    private async Task<Customer> GetCustomerOrThrowAsync(int id, CancellationToken cancellationToken)
    {
        return await _customerRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Customer), id);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static CustomerDto MapToDto(Customer customer)
    {
        return new CustomerDto(
            customer.Id,
            customer.FullName,
            customer.Email,
            customer.Phone,
            customer.Address,
            customer.CreatedAt,
            customer.UpdatedAt);
    }
}
