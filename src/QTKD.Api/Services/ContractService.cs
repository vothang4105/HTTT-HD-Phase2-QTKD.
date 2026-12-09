using QTKD.Api.DTOs;
using QTKD.Api.Exceptions;
using QTKD.Api.Mappings;
using QTKD.Api.Models;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public class ContractService : IContractService
{
    private readonly IContractRepository _contractRepository;
    private readonly ICustomerRepository _customerRepository;

    public ContractService(IContractRepository contractRepository, ICustomerRepository customerRepository)
    {
        _contractRepository = contractRepository;
        _customerRepository = customerRepository;
    }

    public async Task<ContractResponse> GetByIdAsync(int id)
    {
        var contract = await _contractRepository.GetByIdAsync(id);
        if (contract == null)
        {
            throw new NotFoundException($"Không tìm thấy hợp đồng với Id = {id}");
        }

        return contract.ToResponse();
    }

    public async Task<List<ContractResponse>> GetAllAsync()
    {
        var contracts = await _contractRepository.GetAllAsync();
        return contracts.Select(c => c.ToResponse()).ToList();
    }

    public async Task<ContractResponse> CreateAsync(CreateContractRequest request)
    {
        if (request == null)
        {
            throw new BadRequestException("Dữ liệu tạo hợp đồng không được để trống.");
        }

        // CTR-03: Hợp đồng mới không được khởi tạo thẳng ở Approved hoặc trạng thái ngoài Draft
        ValidateInitialStatusForCreate(request.Status);

        var contractNo = ValidationHelper.RequireText(request.ContractNo, "Số hợp đồng (ContractNo)", 50);
        if (await _contractRepository.ExistsByContractNoAsync(contractNo))
        {
            throw new ConflictException($"Số hợp đồng '{contractNo}' đã tồn tại trong hệ thống.");
        }

        var customer = await ValidateActiveCustomerAsync(request.CustomerId);
        var (startDate, endDate) = ValidateOptionalDateRange(request.StartDate, request.EndDate);
        ValidateTotalValueForDraft(request.TotalValue);
        var description = ValidationHelper.NormalizeOptionalText(request.Description, "Nội dung mô tả (Description)", 500);

        var contract = new Contract
        {
            ContractNo = contractNo,
            CustomerId = customer.Id,
            StartDate = startDate,
            EndDate = endDate,
            Status = ContractStatus.Draft,
            TotalValue = request.TotalValue,
            Description = description,
            CreatedAt = DateTime.UtcNow
        };

        await _contractRepository.AddAsync(contract);

        // Gán Customer chỉ để map CustomerName trả về (sau khi đã Add/SaveChanges xong)
        contract.Customer = customer;
        return contract.ToResponse();
    }

    public async Task<ContractResponse> UpdateAsync(int id, UpdateContractRequest request)
    {
        if (request == null)
        {
            throw new BadRequestException("Dữ liệu cập nhật hợp đồng không được để trống.");
        }

        var contract = await _contractRepository.GetByIdForUpdateAsync(id);
        if (contract == null)
        {
            throw new NotFoundException($"Không tìm thấy hợp đồng với Id = {id}");
        }

        // CTR-01: Chỉ cho phép sửa hợp đồng khi đang ở Draft hoặc RevisionRequested
        if (!ContractStatus.EditableStatuses.Contains(contract.Status))
        {
            throw new BusinessRuleException(
                $"Vi phạm CTR-01: Không thể sửa hợp đồng đang ở trạng thái '{contract.Status}'. " +
                $"Chỉ cho phép chỉnh sửa khi hợp đồng ở trạng thái '{ContractStatus.Draft}' hoặc '{ContractStatus.RevisionRequested}'.");
        }

        // CTR-03: Không cho chuyển thẳng Draft/RevisionRequested sang Approved hoặc đổi trạng thái qua PUT
        ValidateRequestedStatusOnUpdate(contract.Status, request.Status, id);

        var contractNo = ValidationHelper.RequireText(request.ContractNo, "Số hợp đồng (ContractNo)", 50);
        if (await _contractRepository.ExistsByContractNoAsync(contractNo, excludeContractId: id))
        {
            throw new ConflictException($"Số hợp đồng '{contractNo}' đã tồn tại trong hệ thống.");
        }

        var customer = await ValidateActiveCustomerAsync(request.CustomerId);
        var (startDate, endDate) = ValidateOptionalDateRange(request.StartDate, request.EndDate);
        ValidateTotalValueForDraft(request.TotalValue);
        var description = ValidationHelper.NormalizeOptionalText(request.Description, "Nội dung mô tả (Description)", 500);

        if (contract.CustomerId != customer.Id)
        {
            contract.Customer = null;
        }

        contract.ContractNo = contractNo;
        contract.CustomerId = customer.Id;
        contract.StartDate = startDate;
        contract.EndDate = endDate;
        contract.TotalValue = request.TotalValue;
        contract.Description = description;

        await _contractRepository.SaveChangesAsync();

        var response = contract.ToResponse();
        response.CustomerName = customer.Name;
        return response;
    }

    public async Task<SubmitContractResponse> SubmitAsync(int id)
    {
        var contract = await _contractRepository.GetByIdForUpdateAsync(id);
        if (contract == null)
        {
            throw new NotFoundException($"Không tìm thấy hợp đồng với Id = {id}");
        }

        // Ngăn gửi lặp hợp đồng đã PendingApproval hoặc đã Approved (TC08)
        if (string.Equals(contract.Status, ContractStatus.PendingApproval, StringComparison.Ordinal))
        {
            throw new ConflictException(
                $"Hợp đồng '{contract.ContractNo}' (Id = {contract.Id}) đã ở trạng thái '{ContractStatus.PendingApproval}', " +
                "không thể gửi trình duyệt lặp lại.");
        }

        if (string.Equals(contract.Status, ContractStatus.Approved, StringComparison.Ordinal))
        {
            throw new ConflictException(
                $"Hợp đồng '{contract.ContractNo}' (Id = {contract.Id}) đã ở trạng thái '{ContractStatus.Approved}', " +
                "không thể gửi trình duyệt.");
        }

        if (!ContractStatus.SubmittableStatuses.Contains(contract.Status))
        {
            throw new BusinessRuleException(
                $"Không thể gửi trình duyệt hợp đồng đang ở trạng thái '{contract.Status}'. " +
                $"Chỉ hợp đồng ở trạng thái '{ContractStatus.Draft}' hoặc '{ContractStatus.RevisionRequested}' mới được gửi.");
        }

        // CTR-02: Kiểm tra Customer hợp lệ, ngày hiệu lực và nội dung/giá trị bắt buộc
        var validationErrors = CollectCtr02ValidationErrors(contract);
        if (validationErrors.Count > 0)
        {
            throw new BusinessRuleException(
                $"Vi phạm CTR-02: Hợp đồng '{contract.ContractNo}' chưa đủ điều kiện gửi trình duyệt: " +
                $"{string.Join("; ", validationErrors)}.");
        }

        // CTR-03: Submit thành công chỉ chuyển sang PendingApproval (không chuyển thẳng sang Approved)
        var previousStatus = contract.Status;
        contract.Status = ContractStatus.PendingApproval;
        await _contractRepository.SaveChangesAsync();

        var submittedAt = DateTime.UtcNow;
        return new SubmitContractResponse
        {
            ContractId = contract.Id,
            ContractNo = contract.ContractNo,
            PreviousStatus = previousStatus,
            CurrentStatus = contract.Status,
            SubmittedAt = submittedAt,
            Message = "Gửi hợp đồng trình duyệt thành công. Trạng thái đã chuyển sang PendingApproval " +
                      "(phiên bản hiện tại mô phỏng bước gửi, chưa xử lý phê duyệt Approval đầy đủ).",
            Contract = contract.ToResponse()
        };
    }

    private async Task<Customer> ValidateActiveCustomerAsync(int customerId)
    {
        if (customerId <= 0)
        {
            throw new BadRequestException("CustomerId phải là số nguyên dương hợp lệ.");
        }

        var customer = await _customerRepository.GetByIdAsync(customerId);
        if (customer == null)
        {
            throw new NotFoundException($"Không tìm thấy khách hàng với Id = {customerId}");
        }

        if (!string.Equals(customer.Status, CustomerStatus.Active, StringComparison.Ordinal))
        {
            throw new BusinessRuleException(
                $"Khách hàng '{customer.Name}' (Id = {customer.Id}) đang ở trạng thái '{customer.Status}', " +
                $"không hợp lệ để gắn vào hợp đồng (yêu cầu trạng thái '{CustomerStatus.Active}').");
        }

        return customer;
    }

    private static void ValidateInitialStatusForCreate(string? requestedStatus)
    {
        if (requestedStatus == null)
        {
            return;
        }

        var trimmed = requestedStatus.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            throw new BadRequestException("Trạng thái hợp đồng (Status) không được để trống nếu được truyền lên.");
        }

        if (string.Equals(trimmed, ContractStatus.Approved, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException(
                $"Vi phạm CTR-03: Không được khởi tạo hợp đồng trực tiếp ở trạng thái '{ContractStatus.Approved}'. " +
                $"Hợp đồng mới phải bắt đầu ở trạng thái '{ContractStatus.Draft}'.");
        }

        if (!string.Equals(trimmed, ContractStatus.Draft, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException(
                $"Hợp đồng mới tạo chỉ được phép ở trạng thái '{ContractStatus.Draft}', không chấp nhận '{trimmed}'.");
        }
    }

    private static void ValidateRequestedStatusOnUpdate(string currentStatus, string? requestedStatus, int contractId)
    {
        if (requestedStatus == null)
        {
            return;
        }

        var trimmed = requestedStatus.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            throw new BadRequestException("Trạng thái hợp đồng (Status) không được để trống nếu được truyền lên.");
        }

        if (string.Equals(trimmed, ContractStatus.Approved, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException(
                $"Vi phạm CTR-03: Không được chuyển hợp đồng thẳng từ '{currentStatus}' sang '{ContractStatus.Approved}'. " +
                $"Vui lòng hoàn tất thông tin và gọi POST /api/contracts/{contractId}/submit để chuyển sang '{ContractStatus.PendingApproval}'.");
        }

        if (!string.Equals(trimmed, currentStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException(
                $"Không thể thay đổi trạng thái từ '{currentStatus}' sang '{trimmed}' qua API cập nhật. " +
                $"Để gửi hợp đồng trình duyệt, vui lòng gọi POST /api/contracts/{contractId}/submit.");
        }
    }

    private static (DateTime? StartDate, DateTime? EndDate) ValidateOptionalDateRange(DateTime? rawStartDate, DateTime? rawEndDate)
    {
        var startDate = ValidationHelper.NormalizeToUtc(rawStartDate);
        var endDate = ValidationHelper.NormalizeToUtc(rawEndDate);

        if (startDate.HasValue && endDate.HasValue && endDate.Value <= startDate.Value)
        {
            throw new BusinessRuleException("Ngày kết thúc hiệu lực (EndDate) phải lớn hơn ngày bắt đầu (StartDate).");
        }

        return (startDate, endDate);
    }

    private static void ValidateTotalValueForDraft(decimal totalValue)
    {
        if (totalValue < 0)
        {
            throw new BadRequestException("Tổng giá trị hợp đồng (TotalValue) không được âm.");
        }
    }

    private static List<string> CollectCtr02ValidationErrors(Contract contract)
    {
        var errors = new List<string>();

        if (contract.Customer == null)
        {
            errors.Add("Không tìm thấy thông tin khách hàng liên kết");
        }
        else if (!string.Equals(contract.Customer.Status, CustomerStatus.Active, StringComparison.Ordinal))
        {
            errors.Add($"Khách hàng '{contract.Customer.Name}' đang ở trạng thái '{contract.Customer.Status}' (yêu cầu '{CustomerStatus.Active}')");
        }

        if (!contract.StartDate.HasValue)
        {
            errors.Add("Thiếu ngày bắt đầu hiệu lực (StartDate)");
        }

        if (!contract.EndDate.HasValue)
        {
            errors.Add("Thiếu ngày kết thúc hiệu lực (EndDate)");
        }

        if (contract.StartDate.HasValue && contract.EndDate.HasValue && contract.EndDate.Value <= contract.StartDate.Value)
        {
            errors.Add("Ngày kết thúc hiệu lực (EndDate) phải lớn hơn ngày bắt đầu (StartDate)");
        }

        if (string.IsNullOrWhiteSpace(contract.Description))
        {
            errors.Add("Thiếu nội dung mô tả hợp đồng bắt buộc (Description)");
        }

        if (contract.TotalValue <= 0)
        {
            errors.Add("Tổng giá trị hợp đồng (TotalValue) phải lớn hơn 0");
        }

        return errors;
    }
}
